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

    public init(
        relayURL: URL? = nil,
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default"
    ) {
        let configuredRelay = ProcessInfo.processInfo.environment["COUPLE_RELAY"] ?? Self.defaultRelay
        self.relayURL = relayURL ?? URL(string: configuredRelay)!
        self.profile = StorageProfile.component(profile)
    }

    private static var defaultRelay: String {
        #if LITTLEHEARTS_PUBLIC
            "wss://littlehearts-relay.neobuilds.workers.dev/ws"
        #else
            "wss://littlehearts-relay-test.neobuilds.workers.dev/ws"
        #endif
    }
}

public enum PairingRole: String, Codable, Sendable { case creator, joiner }

public enum ClientConnection: String, Sendable { case offline, connecting, online, updateNeeded }

public struct CoupleUIState: Sendable, Equatable {
    public var connection: ClientConnection
    public var serverOnline: Bool
    public var partnerOnline: Bool?
    public var isPaired: Bool
    public var pairingRole: PairingRole?
    public var pairingCode: String?
    public var pairingExpiresAt: Int64?
    public var pairingEmojis: [String]
    public var message: MessageContent?
    public var messageID: String?
    public var messageReceivedAt: Int64?
    public var partnerProfileAt: Int64?
    public var lastSentMessage: MessageContent?
    public var lastSentStatus: SendStatus?
    public var hasPendingSend: Bool
    public var avatar: String?
    public var ownAvatar: String?
    public var ownName: String?
    public var partnerName: String
    public var partnerSentName: String?
    public var partnerSentAvatar: String?
    public var partnerNameOverride: String?
    public var partnerAvatarOverride: String?
    public var partnerNameComplete: Bool
    public var theme: AppTheme
    public var autoClearHours: Int
    public var recentEmoji: [String]
    public var unlinkPending: Bool
    public var cancelPending: Bool
    public var supportId: String?
    public var error: String?

    public init(
        connection: ClientConnection = .offline, serverOnline: Bool = false, partnerOnline: Bool? = nil,
        isPaired: Bool = false, pairingRole: PairingRole? = nil, pairingCode: String? = nil,
        pairingExpiresAt: Int64? = nil, pairingEmojis: [String] = [], message: MessageContent? = nil,
        messageID: String? = nil, messageReceivedAt: Int64? = nil, partnerProfileAt: Int64? = nil,
        lastSentMessage: MessageContent? = nil, lastSentStatus: SendStatus? = nil,
        hasPendingSend: Bool = false, avatar: String? = nil, partnerName: String = "Partner",
        ownAvatar: String? = nil, ownName: String? = nil,
        partnerSentName: String? = nil, partnerSentAvatar: String? = nil,
        partnerNameOverride: String? = nil, partnerAvatarOverride: String? = nil,
        partnerNameComplete: Bool = false, theme: AppTheme = .system, autoClearHours: Int = 0,
        recentEmoji: [String] = [], unlinkPending: Bool = false, cancelPending: Bool = false,
        supportId: String? = nil, error: String? = nil
    ) {
        self.connection = connection
        self.serverOnline = serverOnline
        self.partnerOnline = partnerOnline
        self.isPaired = isPaired
        self.pairingRole = pairingRole
        self.pairingCode = pairingCode
        self.pairingExpiresAt = pairingExpiresAt
        self.pairingEmojis = pairingEmojis
        self.message = message
        self.messageID = messageID
        self.messageReceivedAt = messageReceivedAt
        self.partnerProfileAt = partnerProfileAt
        self.lastSentMessage = lastSentMessage
        self.lastSentStatus = lastSentStatus
        self.hasPendingSend = hasPendingSend
        self.avatar = avatar
        self.ownAvatar = ownAvatar
        self.ownName = ownName
        self.partnerName = partnerName
        self.partnerNameOverride = partnerNameOverride
        self.partnerSentName = partnerSentName
        self.partnerSentAvatar = partnerSentAvatar
        self.partnerAvatarOverride = partnerAvatarOverride
        self.partnerNameComplete = partnerNameComplete
        self.theme = theme
        self.autoClearHours = autoClearHours
        self.recentEmoji = recentEmoji
        self.unlinkPending = unlinkPending
        self.cancelPending = cancelPending
        self.error = error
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
    private let traceCleanup: any PairTraceCleanup
    private let legacyKeychainEraser: any LegacyKeychainEraser
    private var persisted: PersistedClientState
    private var credentials: StoredCredentials?
    private var cancelToken: Data?
    private var awaitingPairingResolution = false
    private var pairing: PairingAttempt?
    private var connectionTask: Task<Void, Never>?
    private var autoClearTask: Task<Void, Never>?
    private var isRunning = false
    private var isUninstalling = false
    private var uninstallCleanupPaths: [String] = []
    private var connected = false
    private var ready = false
    private var profileSupported = false
    private var lastPong: Int64 = 0
    private var observers: [UUID: AsyncStream<CoupleUIState>.Continuation] = [:]

    /// Creates a client using the profile's private secret and Application Support state files.
    public static func persistent(configuration: ClientConfiguration = ClientConfiguration()) throws -> Client {
        try Client(
            configuration: configuration,
            secrets: try FileSecretStore(profile: configuration.profile),
            stateStore: FileClientStateStore(profile: configuration.profile),
            transport: URLSessionWebSocketTransport(), eventLog: try FileEventLog(profile: configuration.profile),
            traceCleanup: FilePairTraceCleanup(profile: configuration.profile),
            legacyKeychainEraser: LegacyKeychainCleanup.eraser())
    }

    public init(
        configuration: ClientConfiguration = ClientConfiguration(), secrets: any SecretStore,
        stateStore: any ClientStateStore, transport: any RelayTransport,
        clock: any ClientClock = SystemClientClock(), eventLog: any EventLog = NullEventLog(),
        traceCleanup: any PairTraceCleanup = NullPairTraceCleanup(),
        legacyKeychainEraser: any LegacyKeychainEraser = NullLegacyKeychainEraser()
    ) throws {
        // Read both files before deciding whether corrupt data can be discarded.
        // A failure to read either file must leave the other untouched.
        if let fileSecrets = secrets as? FileSecretStore, let fileState = stateStore as? FileClientStateStore {
            let rawSecrets = try FileSecretStore.readExistingFile(fileSecrets.fileURL)
            let rawState = try FileSecretStore.readExistingFile(fileState.fileURL)
            let rawBackup = try FileSecretStore.readExistingFile(fileSecrets.backupURL)
            var secretsBad = false
            if let rawSecrets {
                do {
                    let values = try JSONDecoder().decode([String: Data].self, from: rawSecrets)
                    if let credentials = values["credentials"] {
                        _ = try JSONDecoder().decode(StoredCredentials.self, from: credentials)
                    } else if values["pair-confirming"] == Data([1]),
                        values[ClientSecretKey.cancelToken] == nil
                    {
                        // Confirmation without either credentials or a cancel token is incomplete state.
                        secretsBad = true
                    }
                } catch { secretsBad = true }
            }
            if let rawState {
                do { _ = try JSONDecoder().decode(PersistedClientState.self, from: rawState) } catch {
                    try fileSecrets.setAsideBadFile(fileState.fileURL)
                }
            }
            if secretsBad {
                try fileSecrets.setAsideBadFile(fileSecrets.fileURL)
                if rawBackup != nil {
                    try fileSecrets.restoreOrSetAsideBackup()
                }
            } else if rawSecrets == nil, rawBackup != nil {
                try fileSecrets.restoreOrSetAsideBackup()
            } else if rawSecrets != nil {
                let values = try JSONDecoder().decode([String: Data].self, from: rawSecrets!)
                if values["credentials"] == nil {
                    // A valid, unpaired main file is authoritative. Old backup copies must
                    // not resurrect a pairing on a later launch.
                    try fileSecrets.removeStaleBackup()
                } else {
                    try fileSecrets.writeBackup()
                }
            }
        }
        var loadedState = try stateStore.load()
        let savedCredentials = try secrets.data(forKey: "credentials").map {
            try JSONDecoder().decode(StoredCredentials.self, from: $0)
        }
        let confirming = try secrets.data(forKey: "pair-confirming") == Data([1])
        if loadedState.pairingUnfinished {
            if confirming, let token = try secrets.data(forKey: "token") {
                try secrets.set(token, forKey: ClientSecretKey.cancelToken)
                loadedState = PersistedClientState(
                    theme: loadedState.theme, autoClearHours: loadedState.autoClearHours,
                    recentEmoji: loadedState.recentEmoji, ownAvatar: loadedState.ownAvatar,
                    ownName: loadedState.ownName)
                try stateStore.save(loadedState)
            } else if savedCredentials != nil {
                // Earlier builds left this flag set after pair.done until About you was completed.
                loadedState.pairingUnfinished = false
                try stateStore.save(loadedState)
            }
        }
        let loadedCancelToken = try secrets.data(forKey: ClientSecretKey.cancelToken)
        if loadedState.unlinkPending || loadedCancelToken != nil
            || loadedState.pairingUnfinished && !confirming && savedCredentials == nil
        {
            try (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
        }
        if loadedState.unlinkPending || loadedCancelToken != nil {
            let theme = loadedState.theme
            let autoClearHours = loadedState.autoClearHours
            loadedState = PersistedClientState(
                theme: theme, autoClearHours: autoClearHours,
                unlinkPending: loadedState.unlinkPending)
            try stateStore.save(loadedState)
        }
        let loadedCredentials = loadedCancelToken == nil ? savedCredentials : nil
        if loadedCancelToken != nil {
            try? secrets.remove("credentials")
            try? secrets.remove("token")
            try? secrets.remove("pair-confirming")
        } else if loadedCredentials == nil, !loadedState.unlinkPending {
            try secrets.remove("token")
        }
        if loadedCredentials == nil || loadedState.unlinkPending {
            try? eventLog.erase()
            try? traceCleanup.clearPairTraces()
            try? legacyKeychainEraser.erase(profile: configuration.profile)
        }
        self.configuration = configuration
        self.secrets = secrets
        self.stateStore = stateStore
        self.transport = transport
        self.clock = clock
        self.eventLog = eventLog
        self.traceCleanup = traceCleanup
        self.legacyKeychainEraser = legacyKeychainEraser
        self.persisted = loadedState
        self.credentials = loadedCredentials
        self.cancelToken = loadedCancelToken
        self.awaitingPairingResolution = confirming
        self.state = CoupleUIState(
            isPaired: loadedCredentials != nil && !confirming, message: loadedState.message,
            messageID: loadedState.messageID,
            messageReceivedAt: loadedState.messageReceivedAt,
            partnerProfileAt: loadedState.partnerProfileAt,
            lastSentMessage: loadedState.lastSentMessage,
            lastSentStatus: loadedState.lastSentStatus, hasPendingSend: loadedState.pending != nil,
            avatar: loadedState.shownPartnerAvatar, partnerName: loadedState.partnerName,
            ownAvatar: loadedState.ownAvatar, ownName: loadedState.ownName,
            partnerSentName: loadedState.partnerSentName,
            partnerSentAvatar: loadedState.avatar,
            partnerNameOverride: loadedState.partnerNameOverride,
            partnerAvatarOverride: loadedState.partnerAvatarOverride,
            partnerNameComplete: loadedState.partnerNameComplete, theme: loadedState.theme,
            autoClearHours: loadedState.autoClearHours, recentEmoji: loadedState.recentEmoji,
            unlinkPending: loadedState.unlinkPending, cancelPending: loadedCancelToken != nil,
            supportId: loadedState.supportId)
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
        scheduleMessageAutoClear()
        isRunning = true
        connectionTask = Task { await connectionLoop() }
    }

    public func stop() async {
        isRunning = false
        let task = connectionTask
        task?.cancel()
        connectionTask = nil
        connected = false
        ready = false
        profileSupported = false
        autoClearTask?.cancel()
        autoClearTask = nil
        await transport.close(code: 1000)
        if let task { await task.value }
        state.connection = .offline
        state.serverOnline = false
        state.partnerOnline = nil
        publish()
    }

    public func exportLog() throws -> Data {
        let contents = try eventLog.export()
        guard let supportId = persisted.supportId else { return contents }
        let header = "Pairing ID: \(Self.formattedSupportId(supportId))\n"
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
        guard cancelToken == nil else { throw ClientCommandError.pairingNotReady }
        guard !state.isPaired else { throw ClientCommandError.alreadyPaired }
        if awaitingPairingResolution {
            try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
            credentials = nil
            awaitingPairingResolution = false
            persisted.pairingUnfinished = false
            try persist()
            try secrets.remove("credentials")
            try secrets.remove("token")
            try secrets.remove("pair-confirming")
        }
        let privateKey = P256.KeyAgreement.PrivateKey()
        let token = try Self.randomData(count: 32)
        pairing = PairingAttempt(role: .creator, token: token, privateKey: privateKey)
        recordEvent("pair_start", id: nil)
        state.pairingRole = .creator
        state.pairingCode = nil
        state.pairingExpiresAt = nil
        state.pairingEmojis = []
        state.error = nil
        publish()
        try await sendFrame(
            "pair.create",
            [
                "v": 1, "token": token.base64EncodedString(),
                "commitment": CoupleCrypto.commitment(privateKey.publicKey.x963Representation).base64EncodedString(),
            ])
    }

    /// Joins a creator's code. Spaces and a hyphen are accepted in any case.
    public func joinPairing(code: String) async throws {
        guard connected else { throw ClientCommandError.notConnected }
        guard cancelToken == nil else { throw ClientCommandError.pairingNotReady }
        let normalized = code.filter { $0 != " " && $0 != "-" }.uppercased()
        let alphabet = Set("ABCDEFGHJKMNPQRSTUVWXYZ23456789")
        guard normalized.count == 6 && normalized.allSatisfy({ alphabet.contains($0) }) else {
            throw ClientCommandError.invalidCode
        }
        if pairing != nil && connected { try? await sendFrame("pair.cancel") }
        let privateKey = P256.KeyAgreement.PrivateKey()
        let token = try Self.randomData(count: 32)
        pairing = PairingAttempt(role: .joiner, token: token, privateKey: privateKey)
        recordEvent("pair_join", id: nil)
        state.pairingRole = .joiner
        state.pairingCode = nil
        state.pairingEmojis = []
        state.error = nil
        publish()
        try await sendFrame(
            "pair.join",
            [
                "v": 1, "token": token.base64EncodedString(), "code": normalized,
                "publicKey": privateKey.publicKey.x963Representation.base64EncodedString(),
            ])
    }

    /// Confirms that the four pairing emojis match on both screens.
    public func confirmPairing() async throws {
        guard let pairing, !state.pairingEmojis.isEmpty else { throw ClientCommandError.pairingNotReady }
        guard let partner = pairing.partnerPublicKey else { throw ClientCommandError.pairingNotReady }
        let pendingCredentials = StoredCredentials(
            token: pairing.token, privateKey: pairing.privateKey.rawRepresentation,
            partnerPublicKey: partner, role: pairing.role)
        try secrets.set(JSONEncoder().encode(pendingCredentials), forKey: "credentials")
        try secrets.set(pairing.token, forKey: "token")
        try secrets.set(Data([1]), forKey: "pair-confirming")
        credentials = pendingCredentials
        awaitingPairingResolution = true
        persisted.pairingUnfinished = true
        try persist()
        try await sendFrame("pair.confirm")
    }

    public func quit() async {
        guard !isUninstalling else { return }
        if persisted.pairingUnfinished || pairing != nil || state.pairingRole != nil || awaitingPairingResolution {
            try? await cancelPairing()
            for _ in 0..<20 {
                if !state.cancelPending { break }
                try? await Task.sleep(nanoseconds: 100_000_000)
            }
        }
    }

    public func cancelPairing() async throws {
        guard pairing != nil || state.pairingRole != nil || awaitingPairingResolution || state.isPaired else {
            resetPairData()
            try? persist()
            state.error = nil
            publish()
            return
        }
        if awaitingPairingResolution || state.isPaired {
            let savedToken = try secrets.data(forKey: "token")
            guard let token = pairing?.token ?? credentials?.token ?? savedToken else {
                throw ClientCommandError.invalidCredentials
            }
            try (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
            try secrets.set(token, forKey: ClientSecretKey.cancelToken)
            cancelToken = token
            credentials = nil
            awaitingPairingResolution = false
            try? secrets.remove("credentials")
            try? secrets.remove("token")
            try? secrets.remove("pair-confirming")
            resetPairData()
            try? persist()
            autoClearTask?.cancel()
            autoClearTask = nil
            pairing = nil
            ready = false
            state = CoupleUIState(
                connection: .offline, theme: persisted.theme,
                autoClearHours: persisted.autoClearHours, cancelPending: true)
            publish()
            if connected { await transport.close(code: 1000) }
            return
        }
        if connected && pairing != nil { try? await sendFrame("pair.cancel") }
        try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
        resetPairData()
        try? persist()
        pairing = nil
        state = CoupleUIState(
            connection: connected ? .online : .offline, serverOnline: connected,
            theme: persisted.theme, autoClearHours: persisted.autoClearHours)
        publish()
    }

    /// Stores one encrypted outgoing message; it remains pending until the relay acknowledges it.
    public func send(_ text: String) async throws {
        guard CoupleCrypto.valid(text) else { throw ClientCommandError.invalidText }
        guard let credentials, state.isPaired else { throw ClientCommandError.notPaired }
        let id = UUID().uuidString.lowercased()
        var senderName = persisted.ownName
        #if DEBUG
            if senderName == nil, let testName = ProcessInfo.processInfo.environment["LITTLEHEARTS_TEST_NAME"] {
                senderName = MessageContent.normalizedName(testName)
            }
        #endif
        let content = MessageContent(
            text: text, sentAt: clock.nowMilliseconds(), avatar: persisted.ownAvatar ?? "", name: senderName)
        let publicKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey).publicKey
            .x963Representation
        let key = try CoupleCrypto.key(
            privateKey: P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey),
            partner: credentials.partnerPublicKey,
            a: credentials.role == .creator ? publicKey : credentials.partnerPublicKey,
            b: credentials.role == .creator ? credentials.partnerPublicKey : publicKey)
        let box = try Messages.seal(content, key: key, sender: publicKey, id: id)
        persisted.pending = PendingMessage(id: id, content: content, box: box)
        persisted.lastSentMessage = content
        persisted.lastSentID = id
        persisted.lastSentStatus = connected && ready ? .sending : .held
        recordEvent("message_sent", id: id)
        try persist()
        state.hasPendingSend = true
        state.lastSentMessage = content
        state.lastSentStatus = persisted.lastSentStatus
        publish()
        if connected && ready {
            do { try await sendPending() } catch {
                persisted.lastSentStatus = connected ? .error : .held
                state.lastSentStatus = persisted.lastSentStatus
                try? persist()
                publish()
                throw error
            }
        }
    }

    /// Clears the locally displayed message and leaves a timestamp watermark to reject older deliveries.
    public func clearMessage() throws {
        persisted.message = nil
        persisted.messageID = nil
        persisted.messageReceivedAt = nil
        try persist()
        state.message = nil
        state.messageID = nil
        state.messageReceivedAt = nil
        autoClearTask?.cancel()
        autoClearTask = nil
        publish()
    }

    /// Our own avatar. It reaches the partner with the next message.
    public func setOwnAvatar(_ emoji: String) throws {
        guard state.isPaired, !persisted.unlinkPending else { throw ClientCommandError.notPaired }
        guard emoji.isEmpty || MessageContent.validAvatar(emoji) else { return }
        persisted.ownAvatar = emoji.isEmpty ? nil : emoji
        try persist()
        state.ownAvatar = emoji.isEmpty ? nil : emoji
        publish()
    }

    public func setOwnName(_ name: String?, complete: Bool = true) async throws {
        guard state.isPaired, !persisted.unlinkPending else { throw ClientCommandError.notPaired }
        let firstCompletion = complete && !persisted.partnerNameComplete
        persisted.ownName = name.flatMap(MessageContent.normalizedName)
        persisted.partnerNameComplete = complete
        try persist()
        state.ownName = persisted.ownName
        state.partnerNameComplete = complete
        publish()
        if firstCompletion { await sendProfileIfEligible() }
    }

    /// Saves both About you fields together so the first profile includes the selected avatar.
    public func completeOwnProfile(name: String?, avatar: String?) async throws {
        guard state.isPaired, !persisted.unlinkPending else { throw ClientCommandError.notPaired }
        let firstCompletion = !persisted.partnerNameComplete
        if let avatar, !avatar.isEmpty, !MessageContent.validAvatar(avatar) { return }
        persisted.ownName = name.flatMap(MessageContent.normalizedName)
        persisted.ownAvatar = avatar.flatMap { $0.isEmpty ? nil : $0 }
        persisted.partnerNameComplete = true
        persisted.pairingUnfinished = false
        try persist()
        state.ownName = persisted.ownName
        state.ownAvatar = persisted.ownAvatar
        state.partnerNameComplete = true
        publish()
        if firstCompletion { await sendProfileIfEligible() }
    }

    public func setPartnerOverrides(name: String?, avatar: String?) throws {
        guard state.isPaired, !persisted.unlinkPending else { throw ClientCommandError.notPaired }
        if let avatar, !avatar.isEmpty, !MessageContent.validAvatar(avatar) { return }
        persisted.partnerNameOverride = name.flatMap(MessageContent.normalizedName).flatMap {
            $0 == "Partner" ? nil : $0
        }
        persisted.partnerAvatarOverride = avatar
        try persist()
        state.partnerNameOverride = persisted.partnerNameOverride
        state.partnerAvatarOverride = persisted.partnerAvatarOverride
        state.partnerName = persisted.partnerName
        state.avatar = persisted.shownPartnerAvatar
        publish()
    }

    public func setPartnerName(_ name: String, complete: Bool = true) throws {
        guard state.isPaired, !persisted.unlinkPending else { throw ClientCommandError.notPaired }
        persisted.partnerNameOverride = MessageContent.normalizedName(name).flatMap { $0 == "Partner" ? nil : $0 }
        persisted.partnerNameComplete = complete
        try persist()
        state.partnerName = persisted.partnerName
        state.partnerNameOverride = persisted.partnerNameOverride
        state.partnerNameComplete = complete
        publish()
    }

    public func setTheme(_ theme: AppTheme) throws {
        persisted.theme = theme
        try persist()
        state.theme = theme
        publish()
    }

    public func setAutoClearHours(_ hours: Int) throws {
        guard [0, 1, 8, 24].contains(hours) else { return }
        if hours > 0 && persisted.message != nil && persisted.messageReceivedAt == nil {
            persisted.messageReceivedAt = clock.nowMilliseconds()
            state.messageReceivedAt = persisted.messageReceivedAt
        }
        persisted.autoClearHours = hours
        try persist()
        state.autoClearHours = hours
        scheduleMessageAutoClear()
        publish()
    }

    public func recordRecentEmoji(_ emoji: String) throws {
        persisted.recentEmoji.removeAll { $0 == emoji }
        persisted.recentEmoji.insert(emoji, at: 0)
        persisted.recentEmoji = Array(persisted.recentEmoji.prefix(12))
        try persist()
        state.recentEmoji = persisted.recentEmoji
        publish()
    }

    /// Immediately removes message and key material. If offline, the token is retained only until unlink completes.
    public func unlink() async throws {
        guard state.isPaired else { throw ClientCommandError.notPaired }
        let savedToken = try secrets.data(forKey: "token")
        guard let token = credentials?.token ?? savedToken else { throw ClientCommandError.notPaired }
        do {
            try (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
            uninstallCleanupPaths = []
        } catch { uninstallCleanupPaths = remainingRecoveryPaths() }
        credentials = nil
        // SecretStore writes may recreate the recovery copy. If its removal failed,
        // leave the main file untouched and never risk writing a fresh linked backup.
        if uninstallCleanupPaths.isEmpty {
            try secrets.set(token, forKey: "token")
            try secrets.removeAll(except: ["token"])
            do {
                try (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
                uninstallCleanupPaths = []
            } catch { uninstallCleanupPaths = remainingRecoveryPaths() }
        }
        resetPairData(unlinkPending: true)
        try persist()
        state = CoupleUIState(
            connection: connected ? .online : .offline, serverOnline: connected,
            theme: persisted.theme, autoClearHours: persisted.autoClearHours,
            unlinkPending: true)
        publish()
        if connected && ready { try await sendFrame("unlink") }
    }

    /// Requests unlink and waits briefly for the relay before local uninstall cleanup proceeds.
    public func unlinkForUninstall(timeout: TimeInterval = 5) async -> Bool {
        let wasPaired = state.isPaired
        if state.isPaired {
            try? await unlink()
        } else if pairing != nil || state.pairingRole != nil || awaitingPairingResolution {
            try? await cancelPairing()
        }
        guard persisted.unlinkPending || cancelToken != nil, timeout > 0 else {
            return !wasPaired || !persisted.unlinkPending
        }
        let deadline = Date().addingTimeInterval(timeout)
        while (persisted.unlinkPending || cancelToken != nil) && Date() < deadline {
            do { try await Task.sleep(for: .milliseconds(50)) } catch { return false }
        }
        return !persisted.unlinkPending && cancelToken == nil && uninstallCleanupPaths.isEmpty
    }

    public func uninstallCleanupFailurePaths() -> [String] { uninstallCleanupPaths }

    private func remainingRecoveryPaths() -> [String] {
        guard let store = secrets as? FileSecretStore else { return [] }
        let folder = store.fileURL.deletingLastPathComponent()
        let names = (try? FileManager.default.contentsOfDirectory(atPath: folder.path)) ?? []
        return names.filter { $0 == store.backupURL.lastPathComponent || $0.hasSuffix(".bad") }
            .map { folder.appendingPathComponent($0).path }.sorted()
    }

    /// Stops the client and removes personal pair data while preserving credentials for reinstall.
    public func keepPairingForUninstall() async throws {
        await prepareForUninstall()
        var kept = PersistedClientState(
            messageID: persisted.messageID, messageWatermark: persisted.messageWatermark,
            messageReceivedAt: persisted.messageReceivedAt,
            shownIDs: persisted.shownIDs, partnerNameComplete: persisted.partnerNameComplete,
            theme: persisted.theme, autoClearHours: persisted.autoClearHours,
            recentEmoji: persisted.recentEmoji, supportId: persisted.supportId,
            ownAvatar: persisted.ownAvatar, ownName: persisted.ownName)
        kept.pairingUnfinished = persisted.pairingUnfinished
        // An unlink or cancel the server has not heard yet must still go out after reinstall.
        kept.unlinkPending = persisted.unlinkPending
        try stateStore.save(kept)
        try secrets.removeAll(except: ["credentials", "token", "pair-confirming", ClientSecretKey.cancelToken])
        persisted = kept
    }

    /// Stops network tasks before uninstall deletes their stores.
    public func prepareForUninstall() async {
        isUninstalling = true
        isRunning = false
        connectionTask?.cancel()
        await transport.close(code: 1000)
        if let connectionTask { await connectionTask.value }
        connectionTask = nil
        connected = false
        ready = false
        profileSupported = false
        autoClearTask?.cancel()
        autoClearTask = nil
    }

    private func connectionLoop() async {
        var attemptIndex = 0
        let delays: [TimeInterval] = [1, 2, 4, 8, 16, 30]
        while isRunning && !Task.isCancelled {
            state.connection = .connecting
            state.serverOnline = false
            state.error = nil
            state.partnerOnline = nil
            if persisted.pending != nil {
                persisted.lastSentStatus = .held
                state.lastSentStatus = .held
                try? persist()
            }
            publish()
            do {
                try await transport.connect(to: configuration.relayURL)
                recordEvent("connect", id: nil)
                connected = true
                ready = false
                lastPong = clock.nowMilliseconds()
                profileSupported = false
                if let cancelToken {
                    try await sendFrame("hello", ["v": 1, "token": cancelToken.base64EncodedString()])
                } else if let credentials {
                    try await sendFrame("hello", ["v": 1, "token": credentials.token.base64EncodedString()])
                } else if persisted.unlinkPending, let token = try secrets.data(forKey: "token") {
                    try await sendFrame("hello", ["v": 1, "token": token.base64EncodedString()])
                } else {
                    state.connection = .online
                    state.serverOnline = true
                    publish()
                }

                let generationKeepalive = Task { await keepaliveLoop() }
                do {
                    while isRunning && !Task.isCancelled {
                        let text = try await transport.receive()
                        if text == "pong" {
                            lastPong = clock.nowMilliseconds()
                            continue
                        }
                        if text == "ping" {
                            try await transport.send("pong")
                            continue
                        }
                        do { await handle(try FrameCodec.decode(text)) } catch {
                            state.error = "Connection error"
                            publish()
                            await transport.close(code: 1002)
                            throw error
                        }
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
                recordEvent("disconnect", id: nil)
                connected = false
                ready = false
                profileSupported = false
                state.serverOnline = false
                state.partnerOnline = nil
                if persisted.pending != nil {
                    persisted.lastSentStatus = .held
                    state.lastSentStatus = .held
                    try? persist()
                }
                if pairing != nil {
                    pairing = nil
                    state.pairingRole = nil
                    state.pairingCode = nil
                    state.pairingEmojis = []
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
            do { try await transport.send("ping") } catch {
                await transport.close(code: 1001)
                return
            }
            if let pairing, pairing.role == .creator, let expiry = pairing.expiresAt, expiry <= clock.nowMilliseconds()
            {
                try? await createPairing()
            }
        }
    }

    private func handle(_ frame: RelayFrame) async {
        if cancelToken != nil {
            switch frame.type {
            case "ready": try? await sendFrame("unlink")
            case "unlinked": await finishUnlink()
            default: break
            }
            return
        }
        switch frame.type {
        case "pair.code":
            if let code = frame["code"], code.count == 6 {
                let split = code.index(code.startIndex, offsetBy: 3)
                state.pairingCode = "\(code[..<split])-\(code[split...])"
            }
            state.pairingExpiresAt = Int64(frame["expiresAt"] ?? "")
            if var pairing {
                pairing.expiresAt = state.pairingExpiresAt
                self.pairing = pairing
            }
            publish()
        case "pair.joined":
            recordEvent("pair_step", id: nil)
            guard var pairing, pairing.role == .creator else { return }
            guard let encoded = frame["publicKey"], let partner = Data(base64Encoded: encoded),
                Self.validPublicKey(partner)
            else {
                try? await sendFrame("pair.cancel")
                self.pairing = nil
                state.pairingRole = nil
                state.pairingEmojis = []
                state.error = "Pairing failed"
                publish()
                return
            }
            pairing.partnerPublicKey = partner
            self.pairing = pairing
            state.pairingEmojis = CoupleCrypto.pairingEmojis(
                a: pairing.privateKey.publicKey.x963Representation, b: partner)
            publish()
            try? await sendFrame(
                "pair.reveal", ["publicKey": pairing.privateKey.publicKey.x963Representation.base64EncodedString()])
        case "pair.revealed":
            recordEvent("pair_step", id: nil)
            guard var pairing, pairing.role == .joiner,
                let encoded = frame["publicKey"], let partner = Data(base64Encoded: encoded),
                Self.validPublicKey(partner),
                let commitment = frame["commitment"], let expected = Data(base64Encoded: commitment),
                CoupleCrypto.commitment(partner) == expected
            else {
                try? await sendFrame("pair.cancel")
                pairing = nil
                state.pairingRole = nil
                state.pairingEmojis = []
                state.error = "Pairing check failed"
                publish()
                return
            }
            pairing.partnerPublicKey = partner
            self.pairing = pairing
            state.pairingEmojis = CoupleCrypto.pairingEmojis(
                a: partner, b: pairing.privateKey.publicKey.x963Representation)
            publish()
        case "pair.done":
            recordEvent("pair_done", id: nil)
            guard let pairing, let partner = pairing.partnerPublicKey else { return }
            if let supportId = frame["supportId"] {
                persisted.supportId = supportId
                try? persist()
            }
            do {
                let stored = StoredCredentials(
                    token: pairing.token, privateKey: pairing.privateKey.rawRepresentation,
                    partnerPublicKey: partner, role: pairing.role)
                try saveCredentials(stored)
                credentials = stored
                self.pairing = nil
                ready = true
                profileSupported = frame.bool("profile") == true
                state.connection = .online
                state.serverOnline = true
                state.isPaired = true
                state.partnerOnline = true
                state.pairingRole = nil
                state.pairingCode = nil
                state.pairingEmojis = []
                state.error = nil
                publish()
                await sendProfileIfEligible()
                if persisted.pending != nil { try? await sendPending() }
            } catch {
                state.error = "Could not save pairing"
                publish()
            }
        case "pair.failed":
            recordEvent("pair_failed", id: nil)
            if frame["reason"] == "expired", let pairing, pairing.role == .creator {
                if pairing.expiresAt == nil { return }
                if pairing.partnerPublicKey == nil {
                    try? await createPairing()
                    return
                }
            }
            try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
            pairing = nil
            state.pairingRole = nil
            state.pairingCode = nil
            state.pairingEmojis = []
            if awaitingPairingResolution {
                credentials = nil
                awaitingPairingResolution = false
                try? secrets.remove("credentials")
                try? secrets.remove("token")
                try? secrets.remove("pair-confirming")
            }
            resetPairData()
            try? persist()
            state.error = frame["reason"] == "expired" ? "Code expired" : "Pairing cancelled"
            publish()
        case "ready":
            recordEvent("ready", id: nil)
            if !persisted.unlinkPending, let supportId = frame["supportId"] {
                persisted.supportId = supportId
                try? persist()
            }
            ready = true
            profileSupported = frame.bool("profile") == true
            if awaitingPairingResolution {
                awaitingPairingResolution = false
                try? secrets.remove("pair-confirming")
            }
            state.connection = .online
            state.serverOnline = true
            state.partnerOnline = frame.bool("partnerOnline")
            state.isPaired = credentials != nil
            if persisted.pending != nil {
                persisted.lastSentStatus = .sending
                state.lastSentStatus = .sending
                try? persist()
            } else if state.partnerOnline == true && persisted.lastSentStatus == .held {
                persisted.lastSentStatus = .sent
                state.lastSentStatus = .sent
                try? persist()
            }
            publish()
            if persisted.unlinkPending {
                try? await sendFrame("unlink")
            } else {
                await sendProfileIfEligible()
                if persisted.pending != nil { try? await sendPending() }
            }
        case "presence":
            state.partnerOnline = frame.bool("partnerOnline")
            if state.partnerOnline == true && persisted.pending == nil && persisted.lastSentStatus == .held {
                persisted.lastSentStatus = .sent
                state.lastSentStatus = .sent
                try? persist()
            }
            publish()
        case "message":
            await receiveMessage(frame)
        case "profile":
            await receiveProfile(frame)
        case "sent":
            guard let id = frame["id"], let pending = persisted.pending, pending.id == id else { return }
            recordEvent("message_acked", id: id)
            persisted.pending = nil
            persisted.lastSentStatus = state.partnerOnline == false ? .held : .sent
            do { try persist() } catch { state.error = "Could not save message" }
            state.hasPendingSend = false
            state.lastSentStatus = persisted.lastSentStatus
            publish()
        case "unlinked":
            await finishUnlink()
        case "error":
            let allowedCodes: Set<String> = [
                "update_needed", "bad_code", "full", "bad_request", "not_paired", "invalid_message", "rate_limited",
            ]
            let rawCode = frame["code"] ?? "bad_request"
            let code = allowedCodes.contains(rawCode) ? rawCode : "bad_request"
            recordEvent("error", id: nil)
            switch code {
            case "update_needed":
                state.connection = .updateNeeded
                state.serverOnline = false
                state.partnerOnline = nil
                state.error = "Update needed"
            case "bad_code":
                pairing = nil
                state.error = "Code not valid"
            case "full":
                pairing = nil
                state.error = "Server is full"
            default:
                if persisted.pending != nil {
                    persisted.lastSentStatus = .error
                    state.lastSentStatus = .error
                    try? persist()
                }
                state.error = "Connection error"
                publish()
                await transport.close(code: 1002)
                return
            }
            publish()
        default: break  // Unknown protocol types are ignored by design.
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
            persisted.message = content
            persisted.messageID = id
            persisted.messageWatermark = content.sentAt
            persisted.messageReceivedAt = clock.nowMilliseconds()
            if persisted.partnerProfileAt.map({ content.sentAt >= $0 }) ?? true {
                persisted.partnerProfileAt = content.sentAt
                if let avatar = content.avatar { persisted.avatar = avatar.isEmpty ? nil : avatar }
                if let name = content.name { persisted.partnerSentName = name }
            }
            state.avatar = persisted.shownPartnerAvatar
            state.partnerName = persisted.partnerName
            state.partnerSentAvatar = persisted.avatar
            state.partnerSentName = persisted.partnerSentName
            recordEvent("message_received", id: id)
            persisted.shownIDs.append(id)
            if persisted.shownIDs.count > 128 { persisted.shownIDs.removeFirst(persisted.shownIDs.count - 128) }
            try persist()
            state.message = content
            state.messageID = id
            state.messageReceivedAt = persisted.messageReceivedAt
            scheduleMessageAutoClear()
            publish()
        } catch {
            // Invalid ciphertext and invalid message content are acknowledged and dropped.
        }
    }

    private func receiveProfile(_ frame: RelayFrame) async {
        guard state.isPaired, !persisted.unlinkPending, cancelToken == nil,
            let box = frame["box"], let credentials
        else { return }
        do {
            let privateKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
            let own = privateKey.publicKey.x963Representation
            let a = credentials.role == .creator ? own : credentials.partnerPublicKey
            let b = credentials.role == .creator ? credentials.partnerPublicKey : own
            let key = try CoupleCrypto.key(privateKey: privateKey, partner: credentials.partnerPublicKey, a: a, b: b)
            let profile = try Profiles.open(box, key: key, sender: credentials.partnerPublicKey)
            if persisted.partnerProfileAt.map({ profile.sentAt >= $0 }) ?? true {
                persisted.partnerProfileAt = profile.sentAt
                if let avatar = profile.avatar { persisted.avatar = avatar.isEmpty ? nil : avatar }
                if let name = profile.name { persisted.partnerSentName = name }
                try persist()
                publish()
            }
        } catch {
            // Invalid ciphertext and invalid profile content are silently dropped.
        }
    }

    private func sendProfileIfEligible() async {
        guard profileSupported, connected, ready, state.isPaired, persisted.partnerNameComplete,
            !persisted.unlinkPending, cancelToken == nil,
            let credentials
        else { return }
        var senderName = persisted.ownName
        #if DEBUG
            if senderName == nil, let testName = ProcessInfo.processInfo.environment["LITTLEHEARTS_TEST_NAME"] {
                senderName = MessageContent.normalizedName(testName)
            }
        #endif
        let profile = ProfileContent(
            sentAt: clock.nowMilliseconds(), avatar: persisted.ownAvatar ?? "", name: senderName)
        guard let privateKey = try? P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey),
            let key = try? CoupleCrypto.key(
                privateKey: privateKey, partner: credentials.partnerPublicKey,
                a: credentials.role == .creator
                    ? privateKey.publicKey.x963Representation : credentials.partnerPublicKey,
                b: credentials.role == .creator ? credentials.partnerPublicKey : privateKey.publicKey.x963Representation
            ),
            let box = try? Profiles.seal(
                profile, key: key,
                sender: privateKey.publicKey.x963Representation)
        else { return }
        // Profiles have no acknowledgement; a failure must not affect message status.
        try? await sendFrame("profile", ["box": box])
    }

    private func sendPending() async throws {
        guard let pending = persisted.pending else { return }
        persisted.lastSentStatus = .sending
        state.lastSentStatus = .sending
        try? persist()
        publish()
        try await sendFrame("send", ["id": pending.id, "box": pending.box])
    }

    private func finishUnlink() async {
        try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
        credentials = nil
        pairing = nil
        ready = false
        awaitingPairingResolution = false
        profileSupported = false
        cancelToken = nil
        try? secrets.removeAll(except: [])
        try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
        resetPairData()
        profileSupported = false
        try? persist()
        state = CoupleUIState(
            connection: connected ? .online : .offline, serverOnline: connected,
            theme: persisted.theme, autoClearHours: persisted.autoClearHours)
        autoClearTask?.cancel()
        autoClearTask = nil
        publish()
    }

    /// Clears all account and pair data while preserving app preferences.
    private func resetPairData(unlinkPending: Bool = false) {
        try? (secrets as? FileSecretStore)?.removeBackupAndBadFiles()
        let theme = persisted.theme
        let autoClearHours = persisted.autoClearHours
        persisted = PersistedClientState(
            theme: theme, autoClearHours: autoClearHours,
            unlinkPending: unlinkPending)
        autoClearTask?.cancel()
        autoClearTask = nil
        try? legacyKeychainEraser.erase(profile: configuration.profile)
        erasePairTraces()
    }

    private func saveCredentials(_ value: StoredCredentials) throws {
        try secrets.set(JSONEncoder().encode(value), forKey: "credentials")
        try secrets.set(value.token, forKey: "token")
        try secrets.remove("pair-confirming")
        awaitingPairingResolution = false
        persisted.unlinkPending = false
        persisted.pairingUnfinished = false
        try persist()
    }

    private func persist() throws {
        guard !isUninstalling else { return }
        try stateStore.save(persisted)
    }

    private func recordEvent(_ event: String, id: String?) {
        guard !isUninstalling, !persisted.unlinkPending else { return }
        eventLog.record(event, id: id)
    }

    private func erasePairTraces() {
        try? eventLog.erase()
        try? traceCleanup.clearPairTraces()
    }

    private func sendFrame(_ type: String, _ fields: [String: Any] = [:]) async throws {
        try await transport.send(FrameCodec.encode(type: type, fields: fields))
    }

    private func publish() {
        state.isPaired = credentials != nil && !awaitingPairingResolution && !persisted.unlinkPending
        state.hasPendingSend = persisted.pending != nil
        state.message = persisted.message
        state.messageID = persisted.messageID
        state.messageReceivedAt = persisted.messageReceivedAt
        state.partnerProfileAt = persisted.partnerProfileAt
        state.lastSentMessage = persisted.lastSentMessage
        state.lastSentStatus = persisted.lastSentStatus
        state.avatar = persisted.shownPartnerAvatar
        state.ownAvatar = persisted.ownAvatar
        state.ownName = persisted.ownName
        state.partnerName = persisted.partnerName
        state.partnerSentName = persisted.partnerSentName
        state.partnerSentAvatar = persisted.avatar
        state.partnerNameOverride = persisted.partnerNameOverride
        state.partnerAvatarOverride = persisted.partnerAvatarOverride
        state.partnerNameComplete = persisted.partnerNameComplete
        state.theme = persisted.theme
        state.autoClearHours = persisted.autoClearHours
        state.recentEmoji = persisted.recentEmoji
        state.supportId = persisted.supportId
        state.unlinkPending = persisted.unlinkPending
        state.cancelPending = cancelToken != nil
        for continuation in observers.values { continuation.yield(state) }
    }

    private func removeObserver(_ id: UUID) { observers.removeValue(forKey: id) }

    private func scheduleMessageAutoClear() {
        autoClearTask?.cancel()
        autoClearTask = nil
        guard persisted.autoClearHours > 0, let id = persisted.messageID,
            let receivedAt = persisted.messageReceivedAt
        else { return }
        let expiresAt = receivedAt + Int64(persisted.autoClearHours) * 60 * 60 * 1_000
        let seconds = max(0, Double(expiresAt - clock.nowMilliseconds()) / 1_000)
        let clock = self.clock
        autoClearTask = Task {
            do {
                try await clock.sleep(for: seconds)
                self.expireMessage(id: id, receivedAt: receivedAt)
            } catch {}
        }
    }

    private func expireMessage(id: String, receivedAt: Int64) {
        guard persisted.messageID == id, persisted.messageReceivedAt == receivedAt else { return }
        try? clearMessage()
    }

    private static func randomData(count: Int) throws -> Data {
        var data = Data(count: count)
        let status = data.withUnsafeMutableBytes { SecRandomCopyBytes(kSecRandomDefault, count, $0.baseAddress!) }
        guard status == errSecSuccess else { throw StorageError.secureRandomUnavailable }
        return data
    }

    private static func validPublicKey(_ data: Data) -> Bool {
        guard data.count == 65, data.first == 4 else { return false }
        return (try? P256.KeyAgreement.PublicKey(x963Representation: data)) != nil
    }
}
