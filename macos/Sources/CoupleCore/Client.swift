import CryptoKit
import Foundation
import Security

public protocol ClientClock: Sendable {
    func nowMilliseconds() -> Int64
    func sleep(for seconds: TimeInterval) async throws
}

public struct SystemClientClock: ClientClock {
    public init() {}
    public func nowMilliseconds() -> Int64 { Int64(Date().timeIntervalSince1970 * 1_000) }
    public func sleep(for seconds: TimeInterval) async throws {
        try await Task.sleep(for: .seconds(seconds))
    }
}

public struct ClientConfiguration: Sendable {
    public let relayURL: URL
    public let profile: String

    public init(relayURL: URL = URL(string: ProcessInfo.processInfo.environment["COUPLE_RELAY"] ?? "wss://littlehearts-relay.neobuilds.workers.dev/ws")!,
                profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default") {
        self.relayURL = relayURL
        self.profile = StorageProfile.component(profile)
    }
}

public enum PairingRole: String, Codable, Sendable { case creator, joiner }

public enum ClientConnection: String, Sendable { case offline, connecting, online, updateNeeded }

public struct CoupleUIState: Sendable, Equatable {
    public var connection: ClientConnection
    public var serverOnline: Bool
    public var partnerOnline: Bool
    public var isPaired: Bool
    public var pairingRole: PairingRole?
    public var pairingCode: String?
    public var pairingExpiresAt: Int64?
    public var pairingEmojis: [String]
    public var message: MessageContent?
    public var hasPendingSend: Bool
    public var avatar: String
    public var unlinkPending: Bool
    public var supportId: String?
    public var error: String?

    public init(connection: ClientConnection = .offline, serverOnline: Bool = false, partnerOnline: Bool = false,
                isPaired: Bool = false, pairingRole: PairingRole? = nil, pairingCode: String? = nil,
                pairingExpiresAt: Int64? = nil, pairingEmojis: [String] = [], message: MessageContent? = nil,
                hasPendingSend: Bool = false, avatar: String = "heart", unlinkPending: Bool = false,
                supportId: String? = nil, error: String? = nil) {
        self.connection = connection; self.serverOnline = serverOnline; self.partnerOnline = partnerOnline
        self.isPaired = isPaired; self.pairingRole = pairingRole; self.pairingCode = pairingCode
        self.pairingExpiresAt = pairingExpiresAt; self.pairingEmojis = pairingEmojis; self.message = message
        self.hasPendingSend = hasPendingSend; self.avatar = avatar; self.unlinkPending = unlinkPending; self.error = error
        self.supportId = supportId
    }
}

public enum ClientCommandError: Swift.Error, Equatable {
    case notConnected, notPaired, alreadyPaired, pairingNotReady, invalidCode, invalidText, invalidCredentials
}

private struct StoredCredentials: Codable, Sendable {
    let token: Data
    let privateKey: Data
    let partnerPublicKey: Data
    let role: PairingRole
}

private struct PairingAttempt {
    let role: PairingRole
    let token: Data
    let privateKey: P256.KeyAgreement.PrivateKey
    var partnerPublicKey: Data?
    var expiresAt: Int64?
}

public actor Client {
    public private(set) var state: CoupleUIState

    private let configuration: ClientConfiguration
    private let secrets: any SecretStore
    private let stateStore: any ClientStateStore
    private let transport: any RelayTransport
    private let clock: any ClientClock
    private let eventLog: any EventLog
    private var persisted: PersistedClientState
    private var credentials: StoredCredentials?
    private var awaitingPairingResolution = false
    private var pairing: PairingAttempt?
    private var connectionTask: Task<Void, Never>?
    private var isRunning = false
    private var connected = false
    private var ready = false
    private var lastPong: Int64 = 0
    private var observers: [UUID: AsyncStream<CoupleUIState>.Continuation] = [:]

    /// Creates a client using the profile's Keychain service and Application Support state file.
    public static func persistent(configuration: ClientConfiguration = ClientConfiguration()) throws -> Client {
        try Client(configuration: configuration,
                   secrets: KeychainSecretStore(profile: configuration.profile),
                   stateStore: FileClientStateStore(profile: configuration.profile),
                   transport: URLSessionWebSocketTransport(), eventLog: try FileEventLog(profile: configuration.profile))
    }

    public init(configuration: ClientConfiguration = ClientConfiguration(), secrets: any SecretStore,
                stateStore: any ClientStateStore, transport: any RelayTransport,
                clock: any ClientClock = SystemClientClock(), eventLog: any EventLog = NullEventLog()) throws {
        let loadedState = try stateStore.load()
        let loadedCredentials = try secrets.data(forKey: "credentials").map { try JSONDecoder().decode(StoredCredentials.self, from: $0) }
        let confirming = try secrets.data(forKey: "pair-confirming") == Data([1])
        if loadedCredentials == nil, !loadedState.unlinkPending { try secrets.remove("token") }
        self.configuration = configuration
        self.secrets = secrets
        self.stateStore = stateStore
        self.transport = transport
        self.clock = clock
        self.eventLog = eventLog
        self.persisted = loadedState
        self.credentials = loadedCredentials
        self.awaitingPairingResolution = confirming
        self.state = CoupleUIState(isPaired: loadedCredentials != nil && !confirming, message: loadedState.message,
                                   hasPendingSend: loadedState.pending != nil, avatar: loadedState.avatar,
                                   unlinkPending: loadedState.unlinkPending, supportId: loadedState.supportId)
    }

    /// Subscribe to an initial UI snapshot and every subsequent state change.
    public func updates() -> AsyncStream<CoupleUIState> {
        let id = UUID()
        return AsyncStream { continuation in
            observers[id] = continuation
            continuation.yield(state)
            continuation.onTermination = { @Sendable _ in Task { await self.removeObserver(id) } }
        }
    }

    public func start() {
        guard !isRunning else { return }
        isRunning = true
        connectionTask = Task { await connectionLoop() }
    }

    public func stop() async {
        isRunning = false
        connectionTask?.cancel()
        connectionTask = nil
        connected = false
        ready = false
        await transport.close(code: 1000)
        state.connection = .offline
        state.serverOnline = false
        state.partnerOnline = false
        publish()
    }

    public func exportLog() throws -> Data {
        let contents = try eventLog.export()
        guard let supportId = persisted.supportId else { return contents }
        let header = "Support ID: \(Self.formattedSupportId(supportId))\n"
        return Data((header + String(decoding: contents, as: UTF8.self)).utf8)
    }

    public static func formattedSupportId(_ supportId: String) -> String {
        guard supportId.count == 6 else { return supportId }
        let split = supportId.index(supportId.startIndex, offsetBy: 3)
        return "\(supportId[..<split])-\(supportId[split...])"
    }

    /// Starts or refreshes the creator's 10 minute pairing code.
    public func createPairing() async throws {
        guard connected else { throw ClientCommandError.notConnected }
        guard !state.isPaired else { throw ClientCommandError.alreadyPaired }
        if awaitingPairingResolution {
            credentials = nil; awaitingPairingResolution = false
            try secrets.remove("credentials"); try secrets.remove("token"); try secrets.remove("pair-confirming")
        }
        let privateKey = P256.KeyAgreement.PrivateKey()
        let token = try Self.randomData(count: 32)
        pairing = PairingAttempt(role: .creator, token: token, privateKey: privateKey)
        eventLog.record("pair_start", id: nil)
        state.pairingRole = .creator; state.pairingCode = nil; state.pairingExpiresAt = nil
        state.pairingEmojis = []; state.error = nil
        publish()
        try await sendFrame("pair.create", ["v": 1, "token": token.base64EncodedString(),
                                             "commitment": CoupleCrypto.commitment(privateKey.publicKey.x963Representation).base64EncodedString()])
    }

    /// Joins a creator's code. Spaces and a hyphen are accepted in any case.
    public func joinPairing(code: String) async throws {
        guard connected else { throw ClientCommandError.notConnected }
        let normalized = code.filter { $0 != " " && $0 != "-" }.uppercased()
        let alphabet = Set("ABCDEFGHJKMNPQRSTUVWXYZ23456789")
        guard normalized.count == 6 && normalized.allSatisfy({ alphabet.contains($0) }) else { throw ClientCommandError.invalidCode }
        if pairing != nil && connected { try? await sendFrame("pair.cancel") }
        let privateKey = P256.KeyAgreement.PrivateKey()
        let token = try Self.randomData(count: 32)
        pairing = PairingAttempt(role: .joiner, token: token, privateKey: privateKey)
        eventLog.record("pair_join", id: nil)
        state.pairingRole = .joiner; state.pairingCode = nil; state.pairingEmojis = []; state.error = nil
        publish()
        try await sendFrame("pair.join", ["v": 1, "token": token.base64EncodedString(), "code": normalized,
                                            "publicKey": privateKey.publicKey.x963Representation.base64EncodedString()])
    }

    /// Confirms that the four pairing emojis match on both screens.
    public func confirmPairing() async throws {
        guard let pairing, !state.pairingEmojis.isEmpty else { throw ClientCommandError.pairingNotReady }
        if pairing.role == .creator, let partner = pairing.partnerPublicKey {
            let pendingCredentials = StoredCredentials(token: pairing.token, privateKey: pairing.privateKey.rawRepresentation,
                                                       partnerPublicKey: partner, role: pairing.role)
            try secrets.set(JSONEncoder().encode(pendingCredentials), forKey: "credentials")
            try secrets.set(pairing.token, forKey: "token")
            try secrets.set(Data([1]), forKey: "pair-confirming")
            credentials = pendingCredentials
            awaitingPairingResolution = true
        }
        try await sendFrame("pair.confirm")
    }

    public func cancelPairing() async {
        if connected { try? await sendFrame("pair.cancel") }
        if awaitingPairingResolution {
            credentials = nil; awaitingPairingResolution = false
            try? secrets.remove("credentials"); try? secrets.remove("token"); try? secrets.remove("pair-confirming")
        }
        pairing = nil
        state.pairingRole = nil; state.pairingCode = nil; state.pairingExpiresAt = nil; state.pairingEmojis = []
        publish()
    }

    /// Stores one encrypted outgoing message; it remains pending until the relay acknowledges it.
    public func send(_ text: String) async throws {
        guard CoupleCrypto.valid(text) else { throw ClientCommandError.invalidText }
        guard let credentials, state.isPaired else { throw ClientCommandError.notPaired }
        let id = UUID().uuidString.lowercased()
        let content = MessageContent(text: text, sentAt: clock.nowMilliseconds())
        let publicKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey).publicKey.x963Representation
        let key = try CoupleCrypto.key(privateKey: P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey),
                                       partner: credentials.partnerPublicKey,
                                       a: credentials.role == .creator ? publicKey : credentials.partnerPublicKey,
                                       b: credentials.role == .creator ? credentials.partnerPublicKey : publicKey)
        let box = try Messages.seal(content, key: key, sender: publicKey, id: id)
        persisted.pending = PendingMessage(id: id, content: content, box: box)
        eventLog.record("message_sent", id: id)
        try persist()
        state.hasPendingSend = true
        publish()
        if connected && ready { try await sendPending() }
    }

    /// Clears the locally displayed message and leaves a timestamp watermark to reject older deliveries.
    public func clearMessage() throws {
        persisted.message = nil
        persisted.messageID = nil
        try persist()
        state.message = nil
        publish()
    }

    public func setAvatar(_ identifier: String) throws {
        persisted.avatar = identifier
        try persist()
        state.avatar = identifier
        publish()
    }

    /// Immediately removes message and key material. If offline, the token is retained only until unlink completes.
    public func unlink() async throws {
        guard state.isPaired else { throw ClientCommandError.notPaired }
        let savedToken = try secrets.data(forKey: "token")
        guard let token = credentials?.token ?? savedToken else { throw ClientCommandError.notPaired }
        credentials = nil
        try secrets.remove("credentials")
        try secrets.set(token, forKey: "token")
        persisted.message = nil; persisted.messageID = nil; persisted.messageWatermark = nil
        persisted.pending = nil; persisted.shownIDs = []; persisted.unlinkPending = true
        try persist()
        state.isPaired = false; state.message = nil; state.hasPendingSend = false; state.partnerOnline = false
        state.unlinkPending = true; state.error = nil
        publish()
        if connected && ready { try await sendFrame("unlink") }
    }

    private func connectionLoop() async {
        var attemptIndex = 0
        let delays: [TimeInterval] = [1, 2, 4, 8, 16, 30]
        while isRunning && !Task.isCancelled {
            state.connection = .connecting; state.serverOnline = false; state.error = nil
            publish()
            do {
                try await transport.connect(to: configuration.relayURL)
                eventLog.record("connect", id: nil)
                connected = true; ready = false; lastPong = clock.nowMilliseconds()
                if let credentials {
                    try await sendFrame("hello", ["v": 1, "token": credentials.token.base64EncodedString()])
                } else if persisted.unlinkPending, let token = try secrets.data(forKey: "token") {
                    try await sendFrame("hello", ["v": 1, "token": token.base64EncodedString()])
                } else {
                    state.connection = .online; state.serverOnline = true; publish()
                }

                let generationKeepalive = Task { await keepaliveLoop() }
                do {
                    while isRunning && !Task.isCancelled {
                        let text = try await transport.receive()
                        if text == "pong" { lastPong = clock.nowMilliseconds(); continue }
                        if text == "ping" { try await transport.send("pong"); continue }
                        do { await handle(try FrameCodec.decode(text)) }
                        catch { state.error = "Connection error"; publish(); await transport.close(code: 1002); throw error }
                    }
                } catch {
                    generationKeepalive.cancel()
                    if case RelayTransportError.replaced = error {
                        isRunning = false
                        state.error = nil
                    }
                    throw error
                }
                generationKeepalive.cancel()
            } catch {
                eventLog.record("disconnect", id: nil)
                connected = false; ready = false
                state.serverOnline = false; state.partnerOnline = false
                if pairing != nil {
                    pairing = nil; state.pairingRole = nil; state.pairingCode = nil; state.pairingEmojis = []
                    state.error = "Pairing ended"
                }
                if state.connection != .updateNeeded { state.connection = .offline }
                publish()
                guard isRunning && !Task.isCancelled else { break }
                let delay = delays[min(attemptIndex, delays.count - 1)]
                attemptIndex += 1
                do { try await clock.sleep(for: delay) } catch { break }
            }
        }
        connected = false
    }

    private func keepaliveLoop() async {
        while isRunning && connected && !Task.isCancelled {
            do { try await clock.sleep(for: 30) } catch { return }
            guard isRunning && connected else { return }
            if clock.nowMilliseconds() - lastPong >= 60_000 {
                await transport.close(code: 1001)
                return
            }
            do { try await transport.send("ping") } catch { await transport.close(code: 1001); return }
            if let pairing, pairing.role == .creator, let expiry = pairing.expiresAt, expiry <= clock.nowMilliseconds() {
                try? await createPairing()
            }
        }
    }

    private func handle(_ frame: RelayFrame) async {
        switch frame.type {
        case "pair.code":
            if let code = frame["code"], code.count == 6 {
                let split = code.index(code.startIndex, offsetBy: 3)
                state.pairingCode = "\(code[..<split])-\(code[split...])"
            } else { state.pairingCode = frame["code"] }
            state.pairingExpiresAt = Int64(frame["expiresAt"] ?? "")
            if var pairing { pairing.expiresAt = state.pairingExpiresAt; self.pairing = pairing }
            publish()
        case "pair.joined":
            eventLog.record("pair_step", id: nil)
            guard var pairing, pairing.role == .creator else { return }
            guard let encoded = frame["publicKey"], let partner = Data(base64Encoded: encoded), Self.validPublicKey(partner) else {
                try? await sendFrame("pair.cancel")
                self.pairing = nil; state.pairingRole = nil; state.pairingEmojis = []; state.error = "Pairing failed"
                publish()
                return
            }
            pairing.partnerPublicKey = partner
            self.pairing = pairing
            state.pairingEmojis = CoupleCrypto.pairingEmojis(a: pairing.privateKey.publicKey.x963Representation, b: partner)
            publish()
            try? await sendFrame("pair.reveal", ["publicKey": pairing.privateKey.publicKey.x963Representation.base64EncodedString()])
        case "pair.revealed":
            eventLog.record("pair_step", id: nil)
            guard var pairing, pairing.role == .joiner,
                  let encoded = frame["publicKey"], let partner = Data(base64Encoded: encoded),
                  Self.validPublicKey(partner),
                  let commitment = frame["commitment"], let expected = Data(base64Encoded: commitment),
                  CoupleCrypto.commitment(partner) == expected else {
                try? await sendFrame("pair.cancel")
                pairing = nil
                state.pairingRole = nil; state.pairingEmojis = []; state.error = "Pairing check failed"
                publish()
                return
            }
            pairing.partnerPublicKey = partner
            self.pairing = pairing
            state.pairingEmojis = CoupleCrypto.pairingEmojis(a: partner, b: pairing.privateKey.publicKey.x963Representation)
            publish()
        case "pair.done":
            eventLog.record("pair_done", id: nil)
            guard let pairing, let partner = pairing.partnerPublicKey else { return }
            if let supportId = frame["supportId"] { persisted.supportId = supportId; try? persist() }
            do {
                let stored = StoredCredentials(token: pairing.token, privateKey: pairing.privateKey.rawRepresentation,
                                               partnerPublicKey: partner, role: pairing.role)
                try saveCredentials(stored)
                credentials = stored; self.pairing = nil; ready = true
                state.connection = .online; state.serverOnline = true; state.isPaired = true
                state.pairingRole = nil; state.pairingCode = nil; state.pairingEmojis = []; state.error = nil
                publish()
                if persisted.pending != nil { try? await sendPending() }
            } catch { state.error = "Could not save pairing"; publish() }
        case "pair.failed":
            eventLog.record("pair_failed", id: nil)
            pairing = nil; state.pairingRole = nil; state.pairingCode = nil; state.pairingEmojis = []
            if awaitingPairingResolution {
                credentials = nil; awaitingPairingResolution = false
                try? secrets.remove("credentials"); try? secrets.remove("token"); try? secrets.remove("pair-confirming")
            }
            state.error = frame["reason"] == "expired" ? "Code expired" : "Pairing cancelled"
            publish()
        case "ready":
            eventLog.record("ready", id: nil)
            if let supportId = frame["supportId"] { persisted.supportId = supportId; try? persist() }
            ready = true
            if awaitingPairingResolution {
                awaitingPairingResolution = false
                try? secrets.remove("pair-confirming")
            }
            state.connection = .online; state.serverOnline = true; state.partnerOnline = frame.bool("partnerOnline") ?? false
            state.isPaired = credentials != nil
            publish()
            if persisted.unlinkPending { try? await sendFrame("unlink") }
            else if persisted.pending != nil { try? await sendPending() }
        case "presence":
            state.partnerOnline = frame.bool("partnerOnline") ?? false; publish()
        case "message":
            await receiveMessage(frame)
        case "sent":
            guard let id = frame["id"], let pending = persisted.pending, pending.id == id else { return }
            eventLog.record("message_acked", id: id)
            persisted.pending = nil
            do { try persist() } catch { state.error = "Could not save message" }
            state.hasPendingSend = false; publish()
        case "unlinked":
            await finishUnlink()
        case "error":
            let allowedCodes: Set<String> = ["update_needed", "bad_code", "full", "bad_request", "not_paired", "invalid_message", "rate_limited"]
            let rawCode = frame["code"] ?? "bad_request"
            let code = allowedCodes.contains(rawCode) ? rawCode : "bad_request"
            eventLog.record("error", id: nil)
            switch code {
            case "update_needed": state.connection = .updateNeeded; state.serverOnline = false; state.error = "Update needed"
            case "bad_code": state.error = "Code not valid"
            case "full": state.error = "Server is full"
            default:
                state.error = "Connection error"; publish(); await transport.close(code: 1002); return
            }
            publish()
        default: break // Unknown protocol types are ignored by design.
        }
    }

    private func receiveMessage(_ frame: RelayFrame) async {
        guard let id = frame["id"] else { return }
        defer { try? await sendFrame("ack", ["id": id]) }
        guard !persisted.shownIDs.contains(id), let box = frame["box"], let credentials else { return }
        do {
            let privateKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
            let own = privateKey.publicKey.x963Representation
            let a = credentials.role == .creator ? own : credentials.partnerPublicKey
            let b = credentials.role == .creator ? credentials.partnerPublicKey : own
            let key = try CoupleCrypto.key(privateKey: privateKey, partner: credentials.partnerPublicKey, a: a, b: b)
            let content = try Messages.open(box, key: key, sender: credentials.partnerPublicKey, id: id)
            if let watermark = persisted.messageWatermark, content.sentAt < watermark { return }
            persisted.message = content; persisted.messageID = id; persisted.messageWatermark = content.sentAt
            eventLog.record("message_received", id: id)
            persisted.shownIDs.append(id)
            if persisted.shownIDs.count > 128 { persisted.shownIDs.removeFirst(persisted.shownIDs.count - 128) }
            try persist()
            state.message = content; publish()
        } catch {
            // Invalid ciphertext and invalid message content are acknowledged and dropped.
        }
    }

    private func sendPending() async throws {
        guard let pending = persisted.pending else { return }
        try await sendFrame("send", ["id": pending.id, "box": pending.box])
    }

    private func finishUnlink() async {
        credentials = nil; pairing = nil; ready = false; awaitingPairingResolution = false
        try? secrets.remove("credentials"); try? secrets.remove("token"); try? secrets.remove("pair-confirming")
        persisted = PersistedClientState(avatar: persisted.avatar)
        try? persist()
        state = CoupleUIState(connection: connected ? .online : .offline, serverOnline: connected,
                              avatar: persisted.avatar, supportId: nil)
        publish()
    }

    private func saveCredentials(_ value: StoredCredentials) throws {
        try secrets.set(JSONEncoder().encode(value), forKey: "credentials")
        try secrets.set(value.token, forKey: "token")
        try secrets.remove("pair-confirming")
        awaitingPairingResolution = false
        persisted.unlinkPending = false
        try persist()
    }

    private func persist() throws { try stateStore.save(persisted) }

    private func sendFrame(_ type: String, _ fields: [String: Any] = [:]) async throws {
        try await transport.send(FrameCodec.encode(type: type, fields: fields))
    }

    private func publish() {
        state.isPaired = credentials != nil && !awaitingPairingResolution && !persisted.unlinkPending
        state.hasPendingSend = persisted.pending != nil
        state.message = persisted.message
        state.avatar = persisted.avatar
        state.supportId = persisted.supportId
        state.unlinkPending = persisted.unlinkPending
        for continuation in observers.values { continuation.yield(state) }
    }

    private func removeObserver(_ id: UUID) { observers.removeValue(forKey: id) }

    private static func randomData(count: Int) throws -> Data {
        var data = Data(count: count)
        let status = data.withUnsafeMutableBytes { SecRandomCopyBytes(kSecRandomDefault, count, $0.baseAddress!) }
        guard status == errSecSuccess else { throw StorageError.keychain(status) }
        return data
    }

    private static func validPublicKey(_ data: Data) -> Bool {
        guard data.count == 65, data.first == 4 else { return false }
        return (try? P256.KeyAgreement.PublicKey(x963Representation: data)) != nil
    }
}
