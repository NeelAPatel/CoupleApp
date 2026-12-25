import CryptoKit
import XCTest

@testable import LittleHeartsCore

private enum FakeFailure: Error { case closed }

private struct ImmediateClock: ClientClock {
    let now: Int64
    func nowMilliseconds() -> Int64 { now }
    func sleep(for seconds: TimeInterval) async throws {}
}

private actor FakeTransport: RelayTransport {
    private var incoming: [String] = []
    private var waiter: CheckedContinuation<String, any Error>?
    private var sent: [String] = []
    private var isClosed = false
    private var connections = 0

    func connect(to url: URL) async throws {
        isClosed = false
        connections += 1
    }
    func send(_ text: String) async throws { sent.append(text) }
    func receive() async throws -> String {
        if !incoming.isEmpty { return incoming.removeFirst() }
        if isClosed { throw FakeFailure.closed }
        return try await withCheckedThrowingContinuation { waiter = $0 }
    }
    func close(code: Int) async {
        isClosed = true
        if let waiter {
            self.waiter = nil
            waiter.resume(throwing: code == 4000 ? RelayTransportError.replaced : FakeFailure.closed)
        }
    }
    func inject(_ text: String) {
        if let waiter {
            self.waiter = nil
            waiter.resume(returning: text)
        } else {
            incoming.append(text)
        }
    }
    func frames() -> [RelayFrame] {
        sent.compactMap { try? FrameCodec.decode($0) }
    }
    func countConnections() -> Int { connections }
}

private struct TestCredentials: Decodable {
    let token: Data
    let privateKey: Data
    let partnerPublicKey: Data
    let role: String
}

private struct PairFixture {
    let creator: Client
    let joiner: Client
    let creatorTransport: FakeTransport
    let joinerTransport: FakeTransport
    let creatorSecrets: MemorySecretStore
    let joinerSecrets: MemorySecretStore
    let creatorStore: MemoryClientStateStore
    let joinerStore: MemoryClientStateStore
    let pubA: Data
    let pubB: Data
}

final class ClientTests: XCTestCase {
    private func fileStores(_ label: String) throws -> (URL, FileSecretStore, FileClientStateStore) {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "key-copy-\(label)-\(UUID().uuidString)", isDirectory: true)
        let secrets = try FileSecretStore(profile: label, directory: root)
        let state = try FileClientStateStore(profile: label, directory: root)
        return (root, secrets, state)
    }

    private var validCredentials: Data {
        Data(#"{"token":"AQ==","privateKey":"Ag==","partnerPublicKey":"Aw==","role":"creator"}"#.utf8)
    }

    private func saveLinked(_ secrets: FileSecretStore, _ state: FileClientStateStore) throws {
        try secrets.set(validCredentials, forKey: "credentials")
        try secrets.set(Data([1]), forKey: "token")
        try state.save(PersistedClientState(ownName: "Me"))
    }

    func testGarbageSecretsRestoresBackupAndStaysPaired() async throws {
        let (root, secrets, state) = try fileStores("garbage-secrets")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try Data("garbage".utf8).write(to: secrets.fileURL)
        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let clientState = await client.state
        XCTAssertTrue(clientState.isPaired)
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.fileURL.appendingPathExtension("bad").path))
        XCTAssertEqual(try secrets.data(forKey: "credentials"), validCredentials)
    }

    func testMissingSecretsRestoresBackup() async throws {
        let (root, secrets, state) = try fileStores("missing-secrets")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try FileManager.default.removeItem(at: secrets.fileURL)
        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let clientState = await client.state
        XCTAssertTrue(clientState.isPaired)
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.fileURL.path))
    }

    func testValidUnpairedSecretsRemovesStaleRecoveryCopies() async throws {
        let (root, secrets, state) = try fileStores("unpaired-stale-copy")
        defer { try? FileManager.default.removeItem(at: root) }
        try secrets.set(Data("{}".utf8), forKey: "unrelated")
        try secrets.writeBackup()
        // A .bad file can outlive a prior failed repair too.
        let badURL = secrets.backupURL.appendingPathExtension("bad")
        try Data("bad".utf8).write(to: badURL)
        try Data("stale".utf8).write(to: secrets.backupURL)
        _ = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        XCTAssertFalse(FileManager.default.fileExists(atPath: secrets.backupURL.path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: badURL.path))
    }

    func testUninstallUnlinkSendsDespiteRecoveryCopyDeletionFailure() async throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let secrets = try FileSecretStore(profile: "unlink-delete-fails", directory: root)
        let stateRoot = FileManager.default.temporaryDirectory.appendingPathComponent(
            UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: stateRoot) }
        let store = try FileClientStateStore(profile: "unlink-delete-fails", directory: stateRoot)
        try secrets.set(validCredentials, forKey: "credentials")
        try secrets.set(Data([1]), forKey: "token")
        try store.save(PersistedClientState(ownName: "Me"))
        let transport = FakeTransport()
        let client = try Client(secrets: secrets, stateStore: store, transport: transport)
        await client.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": false, "profile": true]))
        try await waitUntil { (await client.state).connection == .online }
        try FileManager.default.setAttributes(
            [.posixPermissions: 0o500], ofItemAtPath: secrets.fileURL.deletingLastPathComponent().path)
        defer {
            try? FileManager.default.setAttributes(
                [.posixPermissions: 0o700], ofItemAtPath: secrets.fileURL.deletingLastPathComponent().path)
        }

        let result = await client.unlinkForUninstall(timeout: 0.1)
        _ = try await waitFrame("unlink", from: transport)
        XCTAssertFalse(result)
        let cleanupPaths = await client.uninstallCleanupFailurePaths()
        XCTAssertEqual(cleanupPaths, [secrets.backupURL.path])
        await client.stop()
    }

    func testGarbageStateKeepsPairingAndSetsAsideState() async throws {
        let (root, secrets, state) = try fileStores("garbage-state")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try Data("garbage".utf8).write(to: state.fileURL)
        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let clientState = await client.state
        XCTAssertTrue(clientState.isPaired)
        XCTAssertTrue(FileManager.default.fileExists(atPath: state.fileURL.appendingPathExtension("bad").path))
    }

    func testTruncatedStateKeepsPairingAndTruncatedSecretsRestoreBackup() async throws {
        let (root, secrets, state) = try fileStores("truncated-state-secrets")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try Data("{\"message\":".utf8).write(to: state.fileURL)
        let stateRecovery = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let recoveredState = await stateRecovery.state
        XCTAssertTrue(recoveredState.isPaired)
        XCTAssertTrue(FileManager.default.fileExists(atPath: state.fileURL.appendingPathExtension("bad").path))

        try Data("{\"credentials\":".utf8).write(to: secrets.fileURL)
        let secretsRecovery = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let recoveredSecretsState = await secretsRecovery.state
        XCTAssertTrue(recoveredSecretsState.isPaired)
        XCTAssertEqual(try secrets.data(forKey: "credentials"), validCredentials)
    }

    func testConfirmingMarkerWithoutCredentialsRestoresGoodCopy() async throws {
        let (root, secrets, state) = try fileStores("confirming-missing-credentials")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        let backup = try Data(contentsOf: secrets.backupURL)
        try secrets.remove("credentials")
        try secrets.set(Data([1]), forKey: "pair-confirming")
        try secrets.remove(ClientSecretKey.cancelToken)
        try backup.write(to: secrets.backupURL)

        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let recovered = await client.state
        XCTAssertTrue(recovered.isPaired)
        XCTAssertEqual(try secrets.data(forKey: "credentials"), validCredentials)
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.fileURL.appendingPathExtension("bad").path))
    }

    func testOlderUnlinkThenRepairDoesNotRestoreOldBackup() async throws {
        let (root, secrets, state) = try fileStores("downgrade-repair")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        let oldBackup = try Data(contentsOf: secrets.backupURL)

        // Model 1.0.3's file effects: it can remove credentials without knowing about
        // 1.0.4's recovery marker/backup, then a subsequent pairing writes new credentials.
        try secrets.set(Data("{}".utf8), forKey: "unrelated")
        try secrets.remove("credentials")
        try secrets.set(
            Data(#"{"token":"BA==","privateKey":"BQ==","partnerPublicKey":"Bg==","role":"joiner"}"#.utf8),
            forKey: "credentials")
        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let pairedState = await client.state
        XCTAssertTrue(pairedState.isPaired)
        XCTAssertNotEqual(try Data(contentsOf: secrets.backupURL), oldBackup)
        try secrets.remove("credentials")
        let unpaired = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let unpairedState = await unpaired.state
        XCTAssertFalse(unpairedState.isPaired)
    }

    func testBothKeyFilesBadStartsUnpairedAndKeepsBadFiles() async throws {
        let (root, secrets, state) = try fileStores("both-bad")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try Data("garbage".utf8).write(to: secrets.fileURL)
        try Data("garbage".utf8).write(to: secrets.backupURL)
        let client = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        let clientState = await client.state
        XCTAssertFalse(clientState.isPaired)
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.fileURL.appendingPathExtension("bad").path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.backupURL.appendingPathExtension("bad").path))
    }

    func testExistingPairingCreatesBackupOnLaunch() throws {
        let (root, secrets, state) = try fileStores("creates-backup")
        defer { try? FileManager.default.removeItem(at: root) }
        try saveLinked(secrets, state)
        try FileManager.default.removeItem(at: secrets.backupURL)
        _ = try Client(secrets: secrets, stateStore: state, transport: FakeTransport())
        XCTAssertTrue(FileManager.default.fileExists(atPath: secrets.backupURL.path))
    }

    func testUnreadableSecretsAndBackupThrowWithoutChangingFiles() throws {
        for unreadable in ["secrets", "backup"] {
            let (root, secrets, state) = try fileStores("unreadable-\(unreadable)")
            defer { try? FileManager.default.removeItem(at: root) }
            try saveLinked(secrets, state)
            let secretBytes = try Data(contentsOf: secrets.fileURL)
            let backupBytes = try Data(contentsOf: secrets.backupURL)
            let stateBytes = try Data(contentsOf: state.fileURL)
            let blockedURL = unreadable == "secrets" ? secrets.fileURL : secrets.backupURL
            try FileManager.default.setAttributes([.posixPermissions: 0], ofItemAtPath: blockedURL.path)
            XCTAssertThrowsError(try Client(secrets: secrets, stateStore: state, transport: FakeTransport()))
            try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: blockedURL.path)
            XCTAssertEqual(try Data(contentsOf: secrets.fileURL), secretBytes)
            XCTAssertEqual(try Data(contentsOf: secrets.backupURL), backupBytes)
            XCTAssertEqual(try Data(contentsOf: state.fileURL), stateBytes)
        }
    }

    func testCorruptFileStateOrCredentialsStartsFresh() async throws {
        for corruption in ["secrets", "state", "credentials"] {
            let root = FileManager.default.temporaryDirectory.appendingPathComponent(
                UUID().uuidString, isDirectory: true)
            defer { try? FileManager.default.removeItem(at: root) }
            let secrets = try FileSecretStore(profile: "corrupt", directory: root)
            let store = try FileClientStateStore(profile: "corrupt", directory: root)
            try secrets.set(Data("not-json".utf8), forKey: "credentials")
            try store.save(PersistedClientState(ownAvatar: "🐸", ownName: "Saved name"))
            if corruption == "secrets" {
                try Data("not-json".utf8).write(to: secrets.fileURL)
            } else if corruption == "state" {
                try Data("not-json".utf8).write(to: store.fileURL)
                try secrets.set(Data("{}".utf8), forKey: "credentials")
            } else {
                try secrets.set(Data("not-json".utf8), forKey: "credentials")
            }

            let client = try Client(secrets: secrets, stateStore: store, transport: FakeTransport())
            let state = await client.state
            XCTAssertFalse(state.isPaired, corruption)
            let loaded = try store.load()
            if corruption == "state" {
                XCTAssertNil(loaded.ownName, corruption)
                XCTAssertNil(loaded.ownAvatar, corruption)
            } else {
                XCTAssertEqual(loaded.ownName, "Saved name", corruption)
                XCTAssertEqual(loaded.ownAvatar, "🐸", corruption)
            }
        }
    }

    func testUnreadableStateThrowsWithoutChangingEitherFile() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let secrets = try FileSecretStore(profile: "unreadable", directory: root)
        let store = try FileClientStateStore(profile: "unreadable", directory: root)
        try secrets.set(
            Data(#"{"token":"AQ==","privateKey":"AQ==","partnerPublicKey":"AQ==","role":"creator"}"#.utf8),
            forKey: "credentials")
        try store.save(PersistedClientState(ownName: "Me"))
        let secretBytes = try Data(contentsOf: secrets.fileURL)
        let stateBytes = try Data(contentsOf: store.fileURL)
        try FileManager.default.setAttributes([.posixPermissions: 0], ofItemAtPath: store.fileURL.path)
        defer { try? FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: store.fileURL.path) }
        XCTAssertThrowsError(try Client(secrets: secrets, stateStore: store, transport: FakeTransport()))
        try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: store.fileURL.path)
        XCTAssertEqual(try Data(contentsOf: secrets.fileURL), secretBytes)
        XCTAssertEqual(try Data(contentsOf: store.fileURL), stateBytes)
    }

    func testUnlinkedAfterKeepPairingWipesOwnProfile() async throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let secrets = try FileSecretStore(profile: "kept", directory: root)
        let store = try FileClientStateStore(profile: "kept", directory: root)
        try store.save(PersistedClientState(ownAvatar: "🐸", ownName: "Me"))
        let transport = FakeTransport()
        let first = try Client(secrets: secrets, stateStore: store, transport: transport)
        try await first.keepPairingForUninstall()
        try secrets.set(
            Data(#"{"token":"AQ==","privateKey":"AQ==","partnerPublicKey":"AQ==","role":"creator"}"#.utf8),
            forKey: "credentials")
        let reloadedTransport = FakeTransport()
        let reloaded = try Client(secrets: secrets, stateStore: store, transport: reloadedTransport)
        await reloaded.start()
        try await reloadedTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { !(await reloaded.state).isPaired }
        XCTAssertFalse(FileManager.default.fileExists(atPath: secrets.backupURL.path))
        let persisted = try store.load()
        XCTAssertNil(persisted.ownName)
        XCTAssertNil(persisted.ownAvatar)
        let relaunched = try Client(secrets: secrets, stateStore: store, transport: FakeTransport())
        let relaunchedState = await relaunched.state
        XCTAssertFalse(relaunchedState.isPaired)
        await reloaded.stop()
    }

    func testKeepPairingCleanupRetainsOwnSettingsCredentialsAndReplayGuard() async throws {
        let secrets = MemorySecretStore()
        let store = MemoryClientStateStore()
        var saved = PersistedClientState(
            message: MessageContent(text: "private", sentAt: 10), messageID: "m",
            messageWatermark: 10, messageReceivedAt: 10, partnerProfileAt: 9,
            pending: nil, shownIDs: ["m"], avatar: "partner",
            partnerName: "Partner name", partnerNameComplete: true,
            theme: .system, autoClearHours: 8, recentEmoji: ["💛"], supportId: "support",
            ownAvatar: "own", ownName: "Me", partnerNameOverride: "Override")
        saved.lastSentMessage = MessageContent(text: "sent", sentAt: 11)
        try store.save(saved)
        try secrets.set(
            Data(
                "{\"token\":\"AQ==\",\"privateKey\":\"AQ==\",\"partnerPublicKey\":\"AQ==\",\"role\":\"creator\"}".utf8),
            forKey: "credentials")
        try secrets.set(Data([2]), forKey: "token")
        try secrets.set(Data([3]), forKey: "other")
        let client = try Client(secrets: secrets, stateStore: store, transport: FakeTransport())
        try await client.keepPairingForUninstall()
        let kept = try store.load()
        XCTAssertEqual(kept.ownName, "Me")
        XCTAssertEqual(kept.ownAvatar, "own")
        XCTAssertEqual(kept.shownIDs, ["m"])
        XCTAssertEqual(kept.messageWatermark, 10)
        XCTAssertEqual(kept.theme, .system)
        XCTAssertEqual(kept.autoClearHours, 8)
        XCTAssertEqual(kept.recentEmoji, ["💛"])
        XCTAssertEqual(kept.supportId, "support")
        XCTAssertNil(kept.message)
        XCTAssertNil(kept.partnerProfileAt)
        XCTAssertNil(kept.partnerNameOverride)
        XCTAssertNil(kept.avatar)
        XCTAssertNil(kept.lastSentMessage)
        XCTAssertNil(try secrets.data(forKey: "other"))
        XCTAssertNotNil(try secrets.data(forKey: "credentials"))
    }

    func testExpiredCreatorCodeRefreshesInBothOrders() async throws {
        for refreshFirst in [true, false] {
            let transport = FakeTransport()
            let client = try Client(
                secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: transport)
            await client.start()
            try await waitUntil { await client.state.serverOnline }
            try await client.createPairing()
            try await transport.inject(
                FrameCodec.encode(type: "pair.code", fields: ["code": "ABCDEF", "expiresAt": 2_000_000_000_000]))
            try await waitUntil { await client.state.pairingCode == "ABC-DEF" }
            if refreshFirst { try await client.createPairing() }
            let count = await transport.frames().count
            try await transport.inject(FrameCodec.encode(type: "pair.failed", fields: ["reason": "expired"]))
            if !refreshFirst { _ = try await waitFrame("pair.create", from: transport, after: count) }
            try await transport.inject(
                FrameCodec.encode(type: "pair.code", fields: ["code": "GHJKLM", "expiresAt": 2_000_000_000_000]))
            try await waitUntil { await client.state.pairingCode == "GHJ-KLM" }
            let key = P256.KeyAgreement.PrivateKey().publicKey.x963Representation.base64EncodedString()
            try await transport.inject(FrameCodec.encode(type: "pair.joined", fields: ["publicKey": key]))
            _ = try await waitFrame("pair.reveal", from: transport)
            let state = await client.state
            XCTAssertEqual(state.pairingRole, .creator)
            XCTAssertNil(state.error)
            await client.stop()
        }
    }
    func testDefaultAvatarIsPublicAndSentWithoutBeingStored() async throws {
        let fixture = try await pairedClients()
        let initialCreator = await fixture.creator.state
        let initialJoiner = await fixture.joiner.state
        XCTAssertNil(initialCreator.ownAvatar)
        XCTAssertNil(initialCreator.avatar)
        XCTAssertNil(initialJoiner.ownAvatar)
        XCTAssertNil(initialJoiner.avatar)

        try await fixture.creator.send("hello")
        let outgoing = try await waitFrame("send", from: fixture.creatorTransport)
        let sentState = await fixture.creator.state
        XCTAssertEqual(sentState.lastSentMessage?.avatar, "")
        XCTAssertNil(try fixture.creatorStore.load().ownAvatar)

        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "message", fields: outgoing.fields))
        try await waitUntil { (await fixture.joiner.state).message != nil }
        XCTAssertNil(try fixture.joinerStore.load().avatar)

        try await fixture.joiner.setPartnerOverrides(name: nil, avatar: "🐰")
        let overriddenState = await fixture.joiner.state
        XCTAssertEqual(overriddenState.avatar, "🐰")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testBlankOwnProfileNameRemainsUnset() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: " \n\t ", avatar: nil)
        let state = await fixture.creator.state
        let stored = try fixture.creatorStore.load()
        XCTAssertNil(state.ownName)
        XCTAssertNil(stored.ownName)
        XCTAssertTrue(state.partnerNameComplete)
        XCTAssertTrue(stored.partnerNameComplete)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testAvatarChangesAndOverridesPersist() async throws {
        let f = try await pairedClients()
        try await f.creator.setOwnAvatar("🐱")
        try await f.creator.send("first")
        let first = try await waitFrame("send", from: f.creatorTransport)
        try await f.joinerTransport.inject(FrameCodec.encode(type: "message", fields: first.fields))
        try await waitUntil { (await f.joiner.state).message?.text == "first" }
        XCTAssertEqual(try f.joinerStore.load().avatar, "🐱")
        let credentials = try JSONDecoder().decode(
            TestCredentials.self, from: XCTUnwrap(f.creatorSecrets.data(forKey: "credentials")))
        let own = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
        let key = try CoupleCrypto.key(privateKey: own, partner: credentials.partnerPublicKey, a: f.pubA, b: f.pubB)
        let receivedState = await f.joiner.state
        let timestamp = try XCTUnwrap(receivedState.message?.sentAt)
        for (index, avatar) in ([nil, 5] as [Int?]).enumerated() {
            var body: [String: Any] = ["text": "keep\(index)", "sentAt": timestamp + Int64(index + 1)]
            if let avatar { body["avatar"] = avatar }
            let id = UUID().uuidString.lowercased()
            let box = try CoupleCrypto.seal(
                JSONSerialization.data(withJSONObject: body), key: key, sender: f.pubA, id: id
            ).base64EncodedString()
            try await f.joinerTransport.inject(FrameCodec.encode(type: "message", fields: ["id": id, "box": box]))
            try await waitUntil { (await f.joiner.state).message?.text == "keep\(index)" }
            XCTAssertEqual(try f.joinerStore.load().avatar, "🐱")
        }
        let id = UUID().uuidString.lowercased()
        let box = try Messages.seal(
            MessageContent(text: "clear", sentAt: timestamp + 3, avatar: ""), key: key, sender: f.pubA, id: id)
        try await f.joinerTransport.inject(FrameCodec.encode(type: "message", fields: ["id": id, "box": box]))
        try await waitUntil { (await f.joiner.state).message?.text == "clear" }
        XCTAssertNil(try f.joinerStore.load().avatar)
        try await f.joiner.setPartnerOverrides(name: nil, avatar: "")
        try await f.joiner.completeOwnProfile(name: nil, avatar: nil)
        let restored = try Client(secrets: f.joinerSecrets, stateStore: f.joinerStore, transport: FakeTransport())
        let restoredState = await restored.state
        XCTAssertEqual(restoredState.partnerAvatarOverride, "")
        try await f.creator.setOwnAvatar("")
        let count = await f.creatorTransport.frames().count
        try await f.creator.send("removed")
        let sent = try await waitFrame("send", from: f.creatorTransport, after: count)
        let opened = try CoupleCrypto.open(
            XCTUnwrap(Data(base64Encoded: XCTUnwrap(sent["box"]))), key: key, sender: f.pubA, id: XCTUnwrap(sent["id"]))
        XCTAssertEqual(try JSONDecoder().decode(MessageContent.self, from: opened).avatar, "")
        await f.creator.stop()
        await f.joiner.stop()
    }

    func testPairingBothRolesAndCommitment() async throws {
        let fixture = try await pairedClients()
        let aState = await fixture.creator.state
        let bState = await fixture.joiner.state
        XCTAssertTrue(aState.isPaired)
        XCTAssertTrue(bState.isPaired)
        XCTAssertEqual(aState.connection, .online)
        XCTAssertEqual(aState.partnerOnline, true)
        XCTAssertEqual(bState.partnerOnline, true)
        XCTAssertEqual(aState.pairingEmojis, [])
        XCTAssertEqual(aState.supportId, "ABC123")
        XCTAssertNil(bState.supportId)
        let exportedLog = try await fixture.creator.exportLog()
        XCTAssertTrue(String(decoding: exportedLog, as: UTF8.self).hasPrefix("Pairing ID: ABC-123\n"))
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testRejectedOrDisconnectedAttemptDoesNotSendCancel() async throws {
        for disconnect in [false, true] {
            for retry in [false, true] {
                let transport = FakeTransport()
                let client = try Client(
                    secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: transport,
                    clock: ImmediateClock(now: 0))
                await client.start()
                try await waitUntil { await client.state.serverOnline }
                try await client.joinPairing(code: "ABC-DEF")
                if disconnect {
                    await transport.close(code: 1001)
                    try await waitUntil {
                        let connections = await transport.countConnections()
                        let online = await client.state.serverOnline
                        return connections >= 2 && online
                    }
                } else {
                    try await transport.inject(FrameCodec.encode(type: "error", fields: ["code": "bad_code"]))
                    try await waitUntil { await client.state.error == "Code not valid" }
                }
                if retry { try await client.joinPairing(code: "ABC-DEF") } else { try await client.cancelPairing() }
                let frames = await transport.frames()
                XCTAssertFalse(frames.contains { $0.type == "pair.cancel" })
                await client.stop()
            }
        }
    }

    func testJoinerCancelsOnCommitmentMismatch() async throws {
        let transport = FakeTransport()
        let client = try Client(
            secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: transport)
        await client.start()
        try await waitUntil { await client.state.serverOnline }
        try await client.joinPairing(code: "ABC-DEF")
        _ = try await waitFrame("pair.join", from: transport)
        let key = P256.KeyAgreement.PrivateKey()
        try await transport.inject(
            FrameCodec.encode(
                type: "pair.revealed",
                fields: [
                    "publicKey": key.publicKey.x963Representation.base64EncodedString(),
                    "commitment": Data(repeating: 0, count: 32).base64EncodedString(),
                ]))
        _ = try await waitFrame("pair.cancel", from: transport)
        let state = await client.state
        XCTAssertEqual(state.error, "Pairing check failed")
        XCTAssertFalse(state.isPaired)
        await client.stop()
    }

    func testDedupeStaleDropAckAndClear() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.send("new message")
        let sendFrame = try await waitFrame("send", from: fixture.creatorTransport)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "message", fields: sendFrame.fields))
        try await waitUntil { await fixture.joiner.state.message?.text == "new message" }
        let creatorState = await fixture.creator.state
        XCTAssertEqual(creatorState.lastSentMessage?.text, "new message")

        // Replayed IDs are acked without showing them twice.
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "message", fields: sendFrame.fields))

        let stored = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "credentials"))
        let credentials = try JSONDecoder().decode(TestCredentials.self, from: stored)
        let own = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
        let key = try CoupleCrypto.key(
            privateKey: own, partner: credentials.partnerPublicKey, a: fixture.pubA, b: fixture.pubB)
        let staleID = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"
        let shownState = await fixture.joiner.state
        let shown = try XCTUnwrap(shownState.message)
        let stale = try Messages.seal(
            MessageContent(text: "stale", sentAt: shown.sentAt - 10_000),
            key: key, sender: fixture.pubA, id: staleID)
        try await fixture.joinerTransport.inject(
            FrameCodec.encode(type: "message", fields: ["id": staleID, "box": stale]))
        try await waitUntil { (await fixture.joinerTransport.frames()).filter { $0.type == "ack" }.count >= 3 }
        let state = await fixture.joiner.state
        XCTAssertEqual(state.message?.text, "new message")
        try await fixture.joiner.send("a separate reply")
        _ = try await waitFrame("send", from: fixture.joinerTransport)
        let bothBubbles = await fixture.joiner.state
        XCTAssertEqual(bothBubbles.message?.text, "new message")
        XCTAssertEqual(bothBubbles.lastSentMessage?.text, "a separate reply")
        try await fixture.joiner.clearMessage()
        let clearedState = await fixture.joiner.state
        XCTAssertNil(clearedState.message)
        XCTAssertEqual(clearedState.lastSentMessage?.text, "a separate reply")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testSenderProfileIsSentAndPartnerOverridesStayLocal() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: " Alex ", avatar: "🐱")
        let sentProfile = try await waitFrame("profile", from: fixture.creatorTransport)
        let sentContent = try openOutgoingProfile(sentProfile, fixture: fixture)
        XCTAssertEqual(sentContent.name, "Alex")
        XCTAssertEqual(sentContent.avatar, "🐱")
        try await fixture.creator.send("profile update")
        let outgoing = try await waitFrame("send", from: fixture.creatorTransport)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "message", fields: outgoing.fields))
        try await waitUntil { (await fixture.joiner.state).partnerName == "Alex" }
        let received = await fixture.joiner.state
        XCTAssertEqual(received.avatar, "🐱")
        XCTAssertEqual(received.message?.name, "Alex")
        XCTAssertEqual(received.partnerSentName, "Alex")
        XCTAssertEqual(received.partnerSentAvatar, "🐱")
        XCTAssertEqual(try fixture.joinerStore.load().partnerSentName, "Alex")

        let savedCredentials = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "credentials"))
        let credentials = try JSONDecoder().decode(TestCredentials.self, from: savedCredentials)
        let own = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
        let key = try CoupleCrypto.key(
            privateKey: own, partner: credentials.partnerPublicKey, a: fixture.pubA, b: fixture.pubB)
        let invalidNameID = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb"
        let invalidNameBody = try JSONSerialization.data(withJSONObject: [
            "text": "name is ignored", "sentAt": received.message!.sentAt + 1_000, "name": 7,
        ])
        let invalidNameBox = try CoupleCrypto.seal(invalidNameBody, key: key, sender: fixture.pubA, id: invalidNameID)
            .base64EncodedString()
        try await fixture.joinerTransport.inject(
            FrameCodec.encode(type: "message", fields: ["id": invalidNameID, "box": invalidNameBox]))
        try await waitUntil { (await fixture.joiner.state).message?.text == "name is ignored" }
        let afterInvalidName = await fixture.joiner.state
        XCTAssertEqual(afterInvalidName.partnerName, "Alex")
        XCTAssertEqual(try fixture.joinerStore.load().partnerSentName, "Alex")

        try await fixture.joiner.setPartnerOverrides(name: "Only here", avatar: "🐰")
        let overridden = await fixture.joiner.state
        XCTAssertEqual(overridden.partnerName, "Only here")
        XCTAssertEqual(overridden.avatar, "🐰")
        XCTAssertEqual(overridden.partnerSentName, "Alex")
        XCTAssertEqual(overridden.partnerSentAvatar, "🐱")
        try await fixture.joiner.clearMessage()
        XCTAssertEqual(try fixture.joinerStore.load().partnerSentName, "Alex")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testCompletedAboutYouSendsWhilePartnerIsOffline() async throws {
        let fixture = try await pairedClients()
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "presence", fields: ["partnerOnline": false]))
        try await waitUntil { await fixture.creator.state.partnerOnline == false }
        try await fixture.creator.completeOwnProfile(name: "Offline Alice", avatar: "🐱")
        let frame = try await waitFrame("profile", from: fixture.creatorTransport)
        XCTAssertNotNil(frame["box"])
        let senderState = await fixture.creator.state
        XCTAssertFalse(senderState.hasPendingSend)
        XCTAssertNil(senderState.lastSentStatus)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testRelayWithoutProfileCapabilityGetsNoProfile() async throws {
        let fixture = try await pairedClients(profileSupported: false)
        try await fixture.creator.completeOwnProfile(name: "Alice", avatar: "🐱")
        let sentFrames = await fixture.creatorTransport.frames()
        XCTAssertFalse(sentFrames.contains { $0.type == "profile" })
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testProfileCapabilityIsCurrentConnectionOnly() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: "Alice", avatar: "🐱")
        _ = try await waitFrame("profile", from: fixture.creatorTransport)
        await fixture.creator.stop()

        let transport = FakeTransport()
        let restored = try Client(
            secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore, transport: transport)
        await restored.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": false]))
        try await waitUntil { await restored.state.serverOnline }
        let sentFrames = await transport.frames()
        XCTAssertFalse(sentFrames.contains { $0.type == "profile" })
        await restored.stop()
        await fixture.joiner.stop()
    }

    func testCompletedProfileResendsOnReady() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: "Alice", avatar: "🐱")
        _ = try await waitFrame("profile", from: fixture.creatorTransport)
        await fixture.creator.stop()

        let transport = FakeTransport()
        let restored = try Client(
            secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore, transport: transport)
        await restored.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": false, "profile": true]))
        let frame = try await waitFrame("profile", from: transport)
        let state = await restored.state
        XCTAssertTrue(state.partnerNameComplete)
        XCTAssertEqual(try openOutgoingProfile(frame, fixture: fixture).name, "Alice")
        await restored.stop()
        await fixture.joiner.stop()
    }

    func testLaterProfileEditsWaitForMessage() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: "Alice", avatar: "🐱")
        _ = try await waitFrame("profile", from: fixture.creatorTransport)
        try await fixture.creator.completeOwnProfile(name: "Beatrice", avatar: "🐰")
        let frames = await fixture.creatorTransport.frames()
        XCTAssertEqual(frames.filter { $0.type == "profile" }.count, 1)

        try await fixture.creator.send("updated fields")
        let outgoing = try await waitFrame("send", from: fixture.creatorTransport)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "message", fields: outgoing.fields))
        try await waitUntil { (await fixture.joiner.state).message?.text == "updated fields" }
        let state = await fixture.joiner.state
        XCTAssertEqual(state.partnerName, "Beatrice")
        XCTAssertEqual(state.avatar, "🐰")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testOlderHeldMessageDoesNotUndoNewerProfile() async throws {
        let fixture = try await pairedClients()
        let box = try makeIncomingProfile(
            ProfileContent(sentAt: 2_000, avatar: "🐱", name: "Profile name"), fixture: fixture)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "profile", fields: ["box": box]))
        try await waitUntil { (await fixture.joiner.state).partnerProfileAt == 2_000 }

        let staleID = "cccccccc-cccc-4ccc-8ccc-cccccccccccc"
        let stale = try Messages.seal(
            MessageContent(text: "still shown", sentAt: 1_500, avatar: "🐰", name: "Old name"),
            key: incomingKey(fixture), sender: fixture.pubA, id: staleID)
        try await fixture.joinerTransport.inject(
            FrameCodec.encode(type: "message", fields: ["id": staleID, "box": stale]))
        try await waitUntil { (await fixture.joiner.state).message?.text == "still shown" }
        let state = await fixture.joiner.state
        XCTAssertEqual(state.partnerName, "Profile name")
        XCTAssertEqual(state.avatar, "🐱")
        XCTAssertEqual(state.partnerProfileAt, 2_000)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testLocalOverridesWinOverReceivedProfile() async throws {
        let fixture = try await pairedClients()
        try await fixture.joiner.setPartnerOverrides(name: "My nickname", avatar: "🐰")
        let box = try makeIncomingProfile(ProfileContent(sentAt: 3_000, avatar: "🐱", name: "Alice"), fixture: fixture)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "profile", fields: ["box": box]))
        try await waitUntil { (await fixture.joiner.state).partnerProfileAt == 3_000 }
        let state = await fixture.joiner.state
        XCTAssertEqual(state.partnerName, "My nickname")
        XCTAssertEqual(state.avatar, "🐰")
        XCTAssertEqual(state.partnerSentName, "Alice")
        XCTAssertEqual(state.partnerSentAvatar, "🐱")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testUnlinkClearsPartnerProfileTimestamp() async throws {
        let fixture = try await pairedClients()
        let box = try makeIncomingProfile(ProfileContent(sentAt: 4_000, name: "Alice"), fixture: fixture)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "profile", fields: ["box": box]))
        try await waitUntil { (await fixture.joiner.state).partnerProfileAt == 4_000 }
        try await fixture.joiner.unlink()
        let state = await fixture.joiner.state
        XCTAssertNil(state.partnerProfileAt)
        XCTAssertNil(try fixture.joinerStore.load().partnerProfileAt)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testPendingMessageResendsAfterReconnect() async throws {
        let fixture = try await pairedClients()
        try await fixture.creator.completeOwnProfile(name: nil, avatar: nil)
        try await fixture.creator.send("waiting")
        let original = try await waitFrame("send", from: fixture.creatorTransport)
        await fixture.creator.stop()
        let reconnectTransport = FakeTransport()
        let restored = try Client(
            secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore, transport: reconnectTransport)
        let restoredState = await restored.state
        XCTAssertTrue(restoredState.hasPendingSend)
        await restored.start()
        _ = try await waitFrame("hello", from: reconnectTransport)
        try await reconnectTransport.inject(
            FrameCodec.encode(type: "ready", fields: ["partnerOnline": false, "profile": true]))
        let resent = try await waitFrame("send", from: reconnectTransport)
        XCTAssertEqual(resent["id"], original["id"])
        XCTAssertEqual(resent["box"], original["box"])
        try await reconnectTransport.inject(FrameCodec.encode(type: "sent", fields: ["id": resent["id"]!]))
        try await waitUntil {
            let state = await restored.state
            return !state.hasPendingSend && state.lastSentStatus == .held
        }
        await restored.stop()
        await fixture.joiner.stop()
    }

    func testReplacedSocketDoesNotReconnect() async throws {
        let fixture = try await pairedClients()
        let countBefore = await fixture.creatorTransport.countConnections()
        await fixture.creatorTransport.close(code: 4000)
        try await waitUntil { (await fixture.creator.state).connection == .offline }
        try await Task.sleep(for: .milliseconds(1_100))
        let countAfter = await fixture.creatorTransport.countConnections()
        XCTAssertEqual(countAfter, countBefore)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testCreatorResolvesInterruptedConfirmationWithHello() async throws {
        let fixture = try await pairedClients(complete: false)
        let preRestart = await fixture.creator.state
        XCTAssertFalse(preRestart.isPaired)
        let token = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "token"))
        await fixture.creator.stop()

        let reconnectTransport = FakeTransport()
        let restored = try Client(
            secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore, transport: reconnectTransport)
        let restoredBeforeStart = await restored.state
        XCTAssertFalse(restoredBeforeStart.isPaired)
        await restored.start()
        let hello = try await waitFrame("hello", from: reconnectTransport)
        XCTAssertEqual(hello["token"], token.base64EncodedString())
        try await reconnectTransport.inject(
            FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
        _ = try await waitFrame("unlink", from: reconnectTransport)
        try await reconnectTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { !(await restored.state).cancelPending }
        let finalState = await restored.state
        XCTAssertFalse(finalState.isPaired)
        await restored.stop()
        await fixture.joiner.stop()
    }

    func testRestartStateAndStopBehavior() async throws {
        for mode in ["old", "finished", "aboutYou"] {
            let fixture = try await pairedClients()
            if mode == "finished" {
                try await fixture.creator.completeOwnProfile(name: nil, avatar: nil)
            } else if mode == "old" {
                let encoded = try JSONEncoder().encode(fixture.creatorStore.load())
                var object = try XCTUnwrap(JSONSerialization.jsonObject(with: encoded) as? [String: Any])
                object.removeValue(forKey: "pairingUnfinished")
                let legacy = try JSONDecoder().decode(
                    PersistedClientState.self, from: JSONSerialization.data(withJSONObject: object))
                try fixture.creatorStore.save(legacy)
            } else {
                // Existing Mac builds kept this flag set after pair.done while About you was open.
                var legacy = try fixture.creatorStore.load()
                legacy.pairingUnfinished = true
                try fixture.creatorStore.save(legacy)
            }
            let token = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "token"))
            await fixture.creator.stop()
            let stoppedFrames = await fixture.creatorTransport.frames()
            XCTAssertFalse(stoppedFrames.contains { $0.type == "unlink" })
            let transport = FakeTransport()
            let restored = try Client(
                secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore, transport: transport)
            let state = await restored.state
            XCTAssertTrue(state.isPaired, mode)
            if mode == "aboutYou" { XCTAssertFalse(state.partnerNameComplete) }
            if mode == "aboutYou" { await restored.quit() }
            await restored.start()
            let hello = try await waitFrame("hello", from: transport)
            XCTAssertEqual(hello["token"], token.base64EncodedString())
            try await transport.inject(
                FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
            try await waitUntil { await restored.state.serverOnline }
            let frames = await transport.frames()
            XCTAssertFalse(frames.contains { $0.type == "unlink" }, mode)
            await restored.stop()
            await fixture.joiner.stop()
        }
    }

    func testQuitBeforeAboutYouKeepsLivePair() async throws {
        let fixture = try await pairedClients()
        XCTAssertFalse(try fixture.creatorStore.load().pairingUnfinished)
        await fixture.creator.quit()
        let state = await fixture.creator.state
        XCTAssertTrue(state.isPaired)
        XCTAssertFalse(state.partnerNameComplete)
        let frames = await fixture.creatorTransport.frames()
        XCTAssertFalse(frames.contains { $0.type == "unlink" })
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testStartOverBeforeConfirmCancelsForBothSides() async throws {
        let fixture = try await pairedClients(complete: false)
        let creatorFramesBefore = await fixture.creatorTransport.frames().count

        try await fixture.joiner.cancelPairing()
        _ = try await waitFrame("pair.cancel", from: fixture.joinerTransport)
        try await fixture.creatorTransport.inject(
            FrameCodec.encode(type: "pair.failed", fields: ["reason": "cancelled"]))
        try await waitUntil { await fixture.creator.state.pairingRole == nil }

        let creatorState = await fixture.creator.state
        let joinerState = await fixture.joiner.state
        XCTAssertFalse(creatorState.isPaired)
        XCTAssertFalse(joinerState.isPaired)
        XCTAssertNil(creatorState.pairingRole)
        XCTAssertNil(joinerState.pairingRole)
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: "credentials"))
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))
        XCTAssertGreaterThan(creatorFramesBefore, 0)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testStartOverAfterConfirmBeforePartnerConfirmUnlinksOnReconnect() async throws {
        let fixture = try await pairedClients(complete: false)
        let priorFrameCount = await fixture.creatorTransport.frames().count
        let confirmedToken = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "token"))

        try await fixture.creator.cancelPairing()
        let immediateState = await fixture.creator.state
        XCTAssertTrue(immediateState.cancelPending)
        XCTAssertFalse(immediateState.isPaired)
        XCTAssertNil(immediateState.pairingRole)
        XCTAssertEqual(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken), confirmedToken)
        let hello = try await waitFrame("hello", from: fixture.creatorTransport, after: priorFrameCount)
        XCTAssertEqual(hello["token"], confirmedToken.base64EncodedString())
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { !(await fixture.creator.state).cancelPending }

        try await fixture.joinerTransport.inject(
            FrameCodec.encode(type: "pair.failed", fields: ["reason": "cancelled"]))
        try await waitUntil { await fixture.joiner.state.pairingRole == nil }
        let creatorState = await fixture.creator.state
        let joinerState = await fixture.joiner.state
        XCTAssertFalse(creatorState.isPaired)
        XCTAssertFalse(joinerState.isPaired)
        XCTAssertFalse(creatorState.cancelPending)
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))
        let creatorFrames = await fixture.creatorTransport.frames()
        XCTAssertFalse(creatorFrames.dropFirst(priorFrameCount).contains { $0.type == "pair.cancel" })
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testStartOverAfterJoinerConfirmBeforeCreatorConfirmUnlinksOnReconnect() async throws {
        let fixture = try await pairedClients(complete: false, confirmCreator: false)
        let priorFrameCount = await fixture.joinerTransport.frames().count
        try await fixture.joiner.confirmPairing()
        _ = try await waitFrame("pair.confirm", from: fixture.joinerTransport, after: priorFrameCount)
        XCTAssertNotNil(try fixture.joinerSecrets.data(forKey: "credentials"))

        let confirmedToken = try XCTUnwrap(try fixture.joinerSecrets.data(forKey: "token"))
        let confirmFrameCount = await fixture.joinerTransport.frames().count
        try await fixture.joiner.cancelPairing()
        let hello = try await waitFrame("hello", from: fixture.joinerTransport, after: confirmFrameCount)
        XCTAssertEqual(hello["token"], confirmedToken.base64EncodedString())
        let cancellationState = await fixture.joiner.state
        XCTAssertTrue(cancellationState.cancelPending)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await fixture.creatorTransport.inject(
            FrameCodec.encode(type: "pair.failed", fields: ["reason": "cancelled"]))
        try await waitUntil {
            let a = await fixture.creator.state
            let b = await fixture.joiner.state
            return a.pairingRole == nil && b.pairingRole == nil && !b.cancelPending
        }

        let creatorState = await fixture.creator.state
        let joinerState = await fixture.joiner.state
        XCTAssertFalse(creatorState.isPaired)
        XCTAssertFalse(joinerState.isPaired)
        XCTAssertNil(try fixture.joinerSecrets.data(forKey: "credentials"))
        XCTAssertNil(try fixture.joinerSecrets.data(forKey: ClientSecretKey.cancelToken))
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testStartOverAfterBothConfirmUnlinksPartnerAndReturnsBothToFirstScreen() async throws {
        let fixture = try await pairedClients()
        let partnerPriorFrameCount = await fixture.joinerTransport.frames().count
        await fixture.joiner.stop()
        let priorFrameCount = await fixture.creatorTransport.frames().count
        try await fixture.creator.cancelPairing()

        let hello = try await waitFrame("hello", from: fixture.creatorTransport, after: priorFrameCount)
        XCTAssertEqual(
            hello["token"], try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken)?.base64EncodedString())
        try await fixture.creatorTransport.inject(
            FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
        _ = try await waitFrame("unlink", from: fixture.creatorTransport, after: priorFrameCount)
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "unlinked"))
        await fixture.joiner.start()
        _ = try await waitFrame("hello", from: fixture.joinerTransport, after: partnerPriorFrameCount)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil {
            let a = await fixture.creator.state
            let b = await fixture.joiner.state
            return !a.isPaired && !a.cancelPending && !b.isPaired
        }

        let creatorState = await fixture.creator.state
        let joinerState = await fixture.joiner.state
        XCTAssertNil(creatorState.pairingRole)
        XCTAssertNil(joinerState.pairingRole)
        XCTAssertFalse(joinerState.isPaired)
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testOfflineStartOverPersistsCancelTokenAcrossRestart() async throws {
        let fixture = try await pairedClients()
        await fixture.creator.stop()
        try await fixture.creator.cancelPairing()
        XCTAssertNotNil(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))

        let reconnectTransport = FakeTransport()
        let restored = try Client(
            secrets: fixture.creatorSecrets, stateStore: fixture.creatorStore,
            transport: reconnectTransport)
        let beforeConnect = await restored.state
        XCTAssertTrue(beforeConnect.cancelPending)
        XCTAssertFalse(beforeConnect.isPaired)
        await restored.start()
        let hello = try await waitFrame("hello", from: reconnectTransport)
        let savedToken = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))
        XCTAssertEqual(hello["token"], savedToken.base64EncodedString())
        try await reconnectTransport.inject(
            FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
        _ = try await waitFrame("unlink", from: reconnectTransport)
        try await reconnectTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil {
            let restoredState = await restored.state
            let partnerState = await fixture.joiner.state
            return !restoredState.cancelPending && !partnerState.isPaired
        }
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: ClientSecretKey.cancelToken))
        let joinerState = await fixture.joiner.state
        XCTAssertNil(joinerState.pairingRole)
        await restored.stop()
        await fixture.joiner.stop()
    }

    func testOfflineUnlinkUsesTokenOnNextConnection() async throws {
        let fixture = try await pairedClients()
        try await seedPairProfileData(fixture)
        await fixture.joiner.stop()
        try await fixture.joiner.unlink()
        let offlineState = await fixture.joiner.state
        XCTAssertTrue(offlineState.unlinkPending)
        XCTAssertFalse(offlineState.isPaired)
        XCTAssertNil(offlineState.ownName)
        XCTAssertNil(offlineState.ownAvatar)
        XCTAssertTrue(offlineState.recentEmoji.isEmpty)

        let transport = FakeTransport()
        let restored = try Client(secrets: fixture.joinerSecrets, stateStore: fixture.joinerStore, transport: transport)
        let restoredBeforeConnect = await restored.state
        XCTAssertTrue(restoredBeforeConnect.unlinkPending)
        XCTAssertNil(restoredBeforeConnect.ownName)
        XCTAssertNil(restoredBeforeConnect.ownAvatar)
        XCTAssertTrue(restoredBeforeConnect.recentEmoji.isEmpty)
        XCTAssertEqual(restoredBeforeConnect.theme, .dark)
        XCTAssertEqual(restoredBeforeConnect.autoClearHours, 8)
        await restored.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": false, "profile": true]))
        _ = try await waitFrame("unlink", from: transport)
        try await transport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { !(await restored.state.unlinkPending) }
        XCTAssertNil(try fixture.joinerSecrets.data(forKey: "token"))
        await fixture.creator.stop()
        await fixture.joiner.stop()
        await restored.stop()
    }

    func testAutoClearUsesPersistedReceiptTimeOnRestart() async throws {
        let store = MemoryClientStateStore()
        try store.save(
            PersistedClientState(
                message: MessageContent(text: "expire me", sentAt: 100),
                messageID: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
                messageWatermark: 100, messageReceivedAt: 0, autoClearHours: 1))
        let client = try Client(
            secrets: MemorySecretStore(), stateStore: store, transport: FakeTransport(),
            clock: ImmediateClock(now: 3_600_001))
        let initial = await client.state
        XCTAssertEqual(initial.message?.text, "expire me")
        await client.start()
        try await waitUntil { await client.state.message == nil }
        XCTAssertNil(try store.load().message)
        await client.stop()
    }

    func testReplayAfterClearAndRestart() async throws {
        let f = try await pairedClients()
        try await f.creator.send("once")
        let frame = try await waitFrame("send", from: f.creatorTransport)
        let wire = try FrameCodec.encode(type: "message", fields: frame.fields)
        try await f.joinerTransport.inject(wire)
        try await waitUntil { await f.joiner.state.message?.text == "once" }
        try await f.joiner.completeOwnProfile(name: nil, avatar: nil)
        try await f.joiner.clearMessage()
        let count = await f.joinerTransport.frames().count
        try await f.joinerTransport.inject(wire)
        _ = try await waitFrame("ack", from: f.joinerTransport, after: count)
        let cleared = await f.joiner.state
        XCTAssertNil(cleared.message, "Replay after clear must not be shown")
        await f.joiner.stop()
        let transport = FakeTransport()
        let restored = try Client(secrets: f.joinerSecrets, stateStore: f.joinerStore, transport: transport)
        await restored.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
        try await waitUntil { await restored.state.serverOnline }
        try await transport.inject(wire)
        _ = try await waitFrame("ack", from: transport)
        let restarted = await restored.state
        XCTAssertNil(restarted.message, "Replay after restart must not be shown")
        await restored.stop()
        await f.creator.stop()
    }

    func testJoinPairingRejectsMalformedCodes() async throws {
        let transport = FakeTransport()
        let client = try Client(
            secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: transport)
        await client.start()
        try await waitUntil { await client.state.serverOnline }
        for code in ["ABCDE", "ABCDEFG", "ABCDE0", "ABCDE1", "ABCDEI", "ABCDE!"] {
            do {
                try await client.joinPairing(code: code)
                XCTFail("Malformed code \(code) must be rejected")
            } catch {
                XCTAssertEqual(error as? ClientCommandError, .invalidCode, code)
            }
        }
        let frames = await transport.frames()
        XCTAssertFalse(frames.contains { $0.type == "pair.join" }, "Malformed codes must not reach the relay")
        await client.stop()
    }

    func testExpiredCodeEndsTheJoinersAttempt() async throws {
        let fixture = try await pairedClients(complete: false, confirmCreator: false)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "pair.failed", fields: ["reason": "expired"]))
        try await waitUntil { await fixture.joiner.state.error == "Code expired" }
        let state = await fixture.joiner.state
        XCTAssertNil(state.pairingRole, "Expired attempt must end")
        XCTAssertNil(state.pairingCode, "Expired attempt must drop the code")
        XCTAssertTrue(state.pairingEmojis.isEmpty, "Expired attempt must drop the check emoji")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testPairFailedResetsCreatorAndJoinerBeforeAndAfterConfirmation() async throws {
        for role in ["creator", "joiner"] {
            for confirmed in [false, true] {
                let fixture = try await pairedClients(complete: false, confirmCreator: confirmed)
                let client = role == "creator" ? fixture.creator : fixture.joiner
                let transport = role == "creator" ? fixture.creatorTransport : fixture.joinerTransport
                if role == "joiner", confirmed {
                    try await client.confirmPairing()
                    _ = try await waitFrame("pair.confirm", from: transport)
                }
                try await transport.inject(FrameCodec.encode(type: "pair.failed", fields: ["reason": "cancelled"]))
                try await waitUntil { await client.state.pairingRole == nil }
                let reset = await client.state
                XCTAssertNil(reset.pairingCode)
                XCTAssertTrue(reset.pairingEmojis.isEmpty)
                XCTAssertFalse(reset.isPaired)
                await fixture.creator.stop()
                await fixture.joiner.stop()
            }
        }
    }

    func testPairFailedOnReconnectResetsWaitingCreator() async throws {
        let fixture = try await pairedClients(complete: false)
        await fixture.creatorTransport.close(code: 1001)
        try await waitUntil { await fixture.creatorTransport.countConnections() > 1 }
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "pair.failed", fields: ["reason": "expired"]))
        try await waitUntil { await fixture.creator.state.pairingRole == nil }
        let reset = await fixture.creator.state
        XCTAssertNil(reset.pairingCode)
        XCTAssertTrue(reset.pairingEmojis.isEmpty)
        XCTAssertFalse(reset.isPaired)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testForgedMessagesAndProfilesAreNeverShown() async throws {
        let fixture = try await pairedClients()
        let key = try incomingKey(fixture)
        let messageID = "dddddddd-dddd-4ddd-8ddd-dddddddddddd"
        let plainMessage = try JSONEncoder().encode(MessageContent(text: "forged", sentAt: 5_000)).base64EncodedString()
        var flipped = try XCTUnwrap(
            Data(
                base64Encoded: Messages.seal(
                    MessageContent(text: "tampered", sentAt: 5_000),
                    key: key, sender: fixture.pubA, id: messageID)))
        flipped[flipped.count - 1] ^= 1
        for box in [plainMessage, flipped.base64EncodedString()] {
            let count = await fixture.joinerTransport.frames().count
            try await fixture.joinerTransport.inject(
                FrameCodec.encode(type: "message", fields: ["id": messageID, "box": box]))
            _ = try await waitFrame("ack", from: fixture.joinerTransport, after: count)
            let state = await fixture.joiner.state
            XCTAssertNil(state.message, "Unencrypted or tampered message must never be shown")
            XCTAssertNil(try fixture.joinerStore.load().message, "Unencrypted or tampered message must never be stored")
        }
        let plainProfile = try JSONEncoder().encode(ProfileContent(sentAt: 9_000, avatar: "🐰", name: "Mallory"))
            .base64EncodedString()
        var badProfile = try XCTUnwrap(
            Data(
                base64Encoded: makeIncomingProfile(
                    ProfileContent(sentAt: 9_000, avatar: "🐰", name: "Mallory"), fixture: fixture)))
        badProfile[badProfile.count - 1] ^= 1
        for box in [plainProfile, badProfile.base64EncodedString()] {
            try await fixture.joinerTransport.inject(FrameCodec.encode(type: "profile", fields: ["box": box]))
        }
        // A genuine later profile proves the two forged ones have been processed.
        let good = try makeIncomingProfile(ProfileContent(sentAt: 1_000, name: "Alice"), fixture: fixture)
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "profile", fields: ["box": good]))
        try await waitUntil { await fixture.joiner.state.partnerName == "Alice" }
        let state = await fixture.joiner.state
        XCTAssertNil(state.avatar, "Forged profile must not change the partner")
        XCTAssertEqual(state.partnerProfileAt, 1_000, "Forged profile must not change the partner")
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testUnlinkDeletesKeysAndMessagesOnBothSides() async throws {
        let fixture = try await pairedClients()
        try await seedPairProfileData(fixture)
        try await exchange(fixture)
        try fixture.creatorSecrets.set(Data("old-secret".utf8), forKey: "legacy-extra")
        try await fixture.creator.unlink()
        let immediatelyCleared = await fixture.creator.state
        XCTAssertNil(immediatelyCleared.ownName)
        XCTAssertNil(immediatelyCleared.ownAvatar)
        XCTAssertTrue(immediatelyCleared.recentEmoji.isEmpty)
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: "credentials"), "Unlink must delete keys at once")
        XCTAssertNil(try fixture.creatorSecrets.data(forKey: "pair-confirming"))
        try assertNoMessages(fixture.creatorStore, "unlinking side")
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { await !fixture.creator.state.unlinkPending }
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { await !fixture.joiner.state.isPaired }
        for (secrets, store, side) in [
            (fixture.creatorSecrets, fixture.creatorStore, "unlinking side"),
            (fixture.joinerSecrets, fixture.joinerStore, "partner side"),
        ] {
            for name in ["credentials", "token", "pair-confirming", ClientSecretKey.cancelToken] {
                XCTAssertNil(try secrets.data(forKey: name), "\(side): unlink must delete \(name)")
            }
            try assertNoMessages(store, side)
        }
        XCTAssertNil(
            try fixture.creatorSecrets.data(forKey: "legacy-extra"), "Unlink must clear unknown old secret keys")
        let shown = await fixture.joiner.state
        XCTAssertNil(shown.message, "Partner side must stop showing the message")
        XCTAssertNil(shown.ownName)
        XCTAssertNil(shown.ownAvatar)
        XCTAssertNil(shown.partnerNameOverride)
        XCTAssertNil(shown.partnerAvatarOverride)
        XCTAssertNil(shown.partnerSentName)
        XCTAssertNil(shown.partnerSentAvatar)
        XCTAssertTrue(shown.recentEmoji.isEmpty)
        XCTAssertEqual(shown.theme, .dark)
        XCTAssertEqual(shown.autoClearHours, 8)
        for store in [fixture.creatorStore, fixture.joinerStore] {
            let cleared = try store.load()
            XCTAssertNil(cleared.ownName)
            XCTAssertNil(cleared.ownAvatar)
            XCTAssertNil(cleared.partnerNameOverride)
            XCTAssertNil(cleared.partnerAvatarOverride)
            XCTAssertNil(cleared.partnerSentName)
            XCTAssertNil(cleared.avatar)
            XCTAssertTrue(cleared.recentEmoji.isEmpty)
            XCTAssertEqual(cleared.theme, .dark)
            XCTAssertEqual(cleared.autoClearHours, 8)
        }
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testDelayedPartnerUnlinkAfterRestartClearsAllLocalPairData() async throws {
        let fixture = try await pairedClients()
        try await seedPairProfileData(fixture)
        await fixture.joiner.stop()
        try await fixture.creator.unlink()

        let transport = FakeTransport()
        let restored = try Client(secrets: fixture.joinerSecrets, stateStore: fixture.joinerStore, transport: transport)
        let beforeUnlinkFrame = await restored.state
        XCTAssertTrue(beforeUnlinkFrame.isPaired)
        XCTAssertEqual(beforeUnlinkFrame.ownName, "Joiner")
        await restored.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": false, "profile": true]))
        try await transport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil { !(await restored.state).isPaired }

        let after = await restored.state
        let stored = try fixture.joinerStore.load()
        XCTAssertNil(after.ownName)
        XCTAssertNil(after.ownAvatar)
        XCTAssertNil(after.partnerNameOverride)
        XCTAssertNil(after.partnerAvatarOverride)
        XCTAssertNil(after.partnerSentName)
        XCTAssertNil(after.partnerSentAvatar)
        XCTAssertTrue(after.recentEmoji.isEmpty)
        XCTAssertEqual(after.theme, .dark)
        XCTAssertEqual(after.autoClearHours, 8)
        XCTAssertNil(stored.ownName)
        XCTAssertNil(stored.ownAvatar)
        XCTAssertNil(stored.partnerNameOverride)
        XCTAssertNil(stored.partnerAvatarOverride)
        XCTAssertNil(stored.partnerSentName)
        XCTAssertNil(stored.avatar)
        XCTAssertTrue(stored.recentEmoji.isEmpty)
        XCTAssertEqual(stored.theme, .dark)
        XCTAssertEqual(stored.autoClearHours, 8)
        await restored.stop()
        await fixture.creator.stop()
    }

    func testResettingUnfinishedPairingClearsIdentityAndRecentEmoji() async throws {
        let fixture = try await pairedClients(complete: false, confirmCreator: false)
        try await seedPairProfileData(fixture)

        try await fixture.creator.cancelPairing()
        let creator = await fixture.creator.state
        XCTAssertNil(creator.ownName)
        XCTAssertNil(creator.ownAvatar)
        XCTAssertTrue(creator.recentEmoji.isEmpty)
        try await fixture.joinerTransport.inject(
            FrameCodec.encode(type: "pair.failed", fields: ["reason": "cancelled"]))
        try await waitUntil { await fixture.joiner.state.pairingRole == nil }

        for (client, store) in [(fixture.creator, fixture.creatorStore), (fixture.joiner, fixture.joinerStore)] {
            let state = await client.state
            let persisted = try store.load()
            XCTAssertNil(state.ownName)
            XCTAssertNil(state.ownAvatar)
            XCTAssertNil(state.partnerNameOverride)
            XCTAssertNil(state.partnerAvatarOverride)
            XCTAssertNil(state.partnerSentName)
            XCTAssertNil(state.partnerSentAvatar)
            XCTAssertTrue(state.recentEmoji.isEmpty)
            XCTAssertNil(persisted.ownName)
            XCTAssertNil(persisted.ownAvatar)
            XCTAssertNil(persisted.partnerNameOverride)
            XCTAssertNil(persisted.partnerAvatarOverride)
            XCTAssertNil(persisted.partnerSentName)
            XCTAssertNil(persisted.avatar)
            XCTAssertTrue(persisted.recentEmoji.isEmpty)
            XCTAssertEqual(persisted.theme, .dark)
            XCTAssertEqual(persisted.autoClearHours, 8)
        }
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    func testUnlinkErasesLogsDebugAndNotificationImagesForBothSides() async throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let support = root.appendingPathComponent("Support", isDirectory: true)
        let caches = root.appendingPathComponent("Caches", isDirectory: true)
        let temp = root.appendingPathComponent("Temp", isDirectory: true)
        let supportBase = support.appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
        let logA = try FileEventLog(profile: "creator", directory: supportBase)
        let logB = try FileEventLog(profile: "joiner", directory: supportBase)
        let cleanerA = FilePairTraceCleanup(
            profile: "creator", applicationSupportRoot: support,
            cachesRoot: caches, temporaryRoot: temp)
        let cleanerB = FilePairTraceCleanup(
            profile: "joiner", applicationSupportRoot: support,
            cachesRoot: caches, temporaryRoot: temp)
        let fixture = try await pairedClients(
            eventLogA: logA, eventLogB: logB,
            traceCleanupA: cleanerA, traceCleanupB: cleanerB)
        try await fixture.creator.setOwnName("Me")
        try await fixture.creator.setOwnAvatar("🐸")
        for profile in ["creator", "joiner"] {
            let folder = supportBase.appendingPathComponent(profile, isDirectory: true)
            try Data("trace".utf8).write(to: folder.appendingPathComponent("debug.log"))
            let face = caches.appendingPathComponent(
                "\(AppStorageIdentity.supportFolderName)/NotificationFaces/\(profile)/avatar.png")
            try FileManager.default.createDirectory(
                at: face.deletingLastPathComponent(), withIntermediateDirectories: true)
            try Data("face".utf8).write(to: face)
        }
        XCTAssertFalse(try logA.export().isEmpty)
        XCTAssertFalse(try logB.export().isEmpty)

        try await fixture.creator.unlink()
        try await fixture.creatorTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await fixture.joinerTransport.inject(FrameCodec.encode(type: "unlinked"))
        try await waitUntil {
            let creator = await fixture.creator.state
            let joiner = await fixture.joiner.state
            return !creator.unlinkPending && !joiner.isPaired
        }

        XCTAssertTrue(try logA.export().isEmpty)
        XCTAssertTrue(try logB.export().isEmpty)
        for profile in ["creator", "joiner"] {
            let folder = supportBase.appendingPathComponent(profile, isDirectory: true)
            XCTAssertFalse(FileManager.default.fileExists(atPath: folder.appendingPathComponent("debug.log").path))
            XCTAssertFalse(
                FileManager.default.fileExists(
                    atPath: caches.appendingPathComponent(
                        "\(AppStorageIdentity.supportFolderName)/NotificationFaces/\(profile)"
                    ).path))
        }
        let own = try fixture.creatorStore.load()
        XCTAssertNil(own.ownName)
        XCTAssertNil(own.ownAvatar)
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    /// Credentials as saved by today's app. Do not regenerate with current code.
    func testSavedCredentialsFromThisVersionStillLoad() async throws {
        let vectors = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent("shared/testvectors.json")
        let v = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: vectors)) as? [String: Any])
        let privateKey = try XCTUnwrap(v["privateA"] as? String)
        let partner = try XCTUnwrap(v["pubB"] as? String)
        let saved =
            #"{"token":"AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=","privateKey":"\#(privateKey)","partnerPublicKey":"\#(partner)","role":"creator"}"#
        let secrets = MemorySecretStore()
        try secrets.set(Data(saved.utf8), forKey: "credentials")
        let transport = FakeTransport()
        let client = try Client(secrets: secrets, stateStore: MemoryClientStateStore(), transport: transport)
        let initial = await client.state
        XCTAssertTrue(initial.isPaired, "Saved credentials must survive an update")
        await client.start()
        _ = try await waitFrame("hello", from: transport)
        try await transport.inject(FrameCodec.encode(type: "ready", fields: ["partnerOnline": true, "profile": true]))
        try await waitUntil { await client.state.serverOnline }
        try await client.send("after update")
        _ = try await waitFrame("send", from: transport)
        await client.stop()
    }

    func testNeitherSideConfirmsUntilAsked() async throws {
        let fixture = try await pairedClients(complete: false, confirmCreator: false)
        // Confirmation in pairedClients(complete: false) is manual, so let any automatic one happen first.
        try await Task.sleep(for: .milliseconds(200))
        for (transport, side) in [(fixture.creatorTransport, "creator"), (fixture.joinerTransport, "joiner")] {
            let frames = await transport.frames()
            XCTAssertFalse(
                frames.contains { $0.type == "pair.confirm" }, "\(side) confirmed the emoji without being asked")
        }
        await fixture.creator.stop()
        await fixture.joiner.stop()
    }

    private func exchange(_ f: PairFixture) async throws {
        try await f.creator.send("to joiner")
        let a = try await waitFrame("send", from: f.creatorTransport)
        try await f.joinerTransport.inject(FrameCodec.encode(type: "message", fields: a.fields))
        try await f.joiner.send("to creator")
        let b = try await waitFrame("send", from: f.joinerTransport)
        try await f.creatorTransport.inject(FrameCodec.encode(type: "message", fields: b.fields))
        try await waitUntil {
            let creator = await f.creator.state
            let joiner = await f.joiner.state
            return creator.message != nil && joiner.message != nil
        }
    }

    private func seedPairProfileData(_ fixture: PairFixture) async throws {
        for (client, name, avatar, emoji, partnerAvatar) in [
            (fixture.creator, "Creator", "🐸", "🐰", "🦊"),
            (fixture.joiner, "Joiner", "🐱", "🐼", "🐙"),
        ] {
            // A side that has not finished pairing refuses profile writes.
            let paired = await client.state.isPaired
            if paired {
                try await client.completeOwnProfile(name: name, avatar: avatar)
                try await client.setPartnerOverrides(name: "\(name) nickname", avatar: partnerAvatar)
            }
            try await client.recordRecentEmoji(emoji)
            try await client.setTheme(.dark)
            try await client.setAutoClearHours(8)
        }
    }

    private func assertNoMessages(_ store: MemoryClientStateStore, _ side: String) throws {
        let state = try store.load()
        XCTAssertNil(state.message, "\(side): message must be deleted")
        XCTAssertNil(state.messageID, "\(side): message id must be deleted")
        XCTAssertNil(state.pending, "\(side): pending message must be deleted")
        XCTAssertNil(state.lastSentMessage, "\(side): sent message must be deleted")
    }

    private func pairedClients(
        complete: Bool = true, confirmCreator: Bool = true,
        profileSupported: Bool = true,
        eventLogA: any EventLog = NullEventLog(), eventLogB: any EventLog = NullEventLog(),
        traceCleanupA: any PairTraceCleanup = NullPairTraceCleanup(),
        traceCleanupB: any PairTraceCleanup = NullPairTraceCleanup()
    ) async throws -> PairFixture {
        let transportA = FakeTransport()
        let transportB = FakeTransport()
        let secretsA = MemorySecretStore()
        let secretsB = MemorySecretStore()
        let storeA = MemoryClientStateStore()
        let storeB = MemoryClientStateStore()
        let a = try Client(
            secrets: secretsA, stateStore: storeA, transport: transportA,
            eventLog: eventLogA, traceCleanup: traceCleanupA)
        let b = try Client(
            secrets: secretsB, stateStore: storeB, transport: transportB,
            eventLog: eventLogB, traceCleanup: traceCleanupB)
        await a.start()
        await b.start()
        try await waitUntil {
            let sa = await a.state
            let sb = await b.state
            return sa.serverOnline && sb.serverOnline
        }
        try await a.createPairing()
        let create = try await waitFrame("pair.create", from: transportA)
        try await transportA.inject(
            FrameCodec.encode(type: "pair.code", fields: ["code": "ABCDEFGH", "expiresAt": 2_000_000_000_000]))
        try await b.joinPairing(code: "abc-def")
        let join = try await waitFrame("pair.join", from: transportB)
        let pubB = Data(base64Encoded: join["publicKey"]!)!
        try await transportA.inject(
            FrameCodec.encode(type: "pair.joined", fields: ["publicKey": pubB.base64EncodedString()]))
        let reveal = try await waitFrame("pair.reveal", from: transportA)
        let actualPubA = Data(base64Encoded: reveal["publicKey"]!)!
        let commitment = Data(base64Encoded: create["commitment"]!)!
        try await transportB.inject(
            FrameCodec.encode(
                type: "pair.revealed",
                fields: ["publicKey": actualPubA.base64EncodedString(), "commitment": commitment.base64EncodedString()])
        )
        try await waitUntil {
            let sa = await a.state
            let sb = await b.state
            return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty
        }
        let stateA = await a.state
        let stateB = await b.state
        XCTAssertEqual(stateA.pairingEmojis, stateB.pairingEmojis)
        if confirmCreator {
            try await a.confirmPairing()
            _ = try await waitFrame("pair.confirm", from: transportA)
        }
        if complete {
            if !confirmCreator {
                try await a.confirmPairing()
                _ = try await waitFrame("pair.confirm", from: transportA)
            }
            try await b.confirmPairing()
            _ = try await waitFrame("pair.confirm", from: transportB)
            try await transportA.inject(
                FrameCodec.encode(type: "pair.done", fields: ["supportId": "ABC123", "profile": profileSupported]))
            try await transportB.inject(FrameCodec.encode(type: "pair.done", fields: ["profile": profileSupported]))
            try await waitUntil {
                let sa = await a.state
                let sb = await b.state
                return sa.isPaired && sb.isPaired
            }
        }
        return PairFixture(
            creator: a, joiner: b, creatorTransport: transportA, joinerTransport: transportB,
            creatorSecrets: secretsA, joinerSecrets: secretsB, creatorStore: storeA,
            joinerStore: storeB, pubA: actualPubA, pubB: pubB)
    }

    private func waitFrame(_ type: String, from transport: FakeTransport, after index: Int = 0) async throws
        -> RelayFrame
    {
        for _ in 0..<300 {
            let frames = await transport.frames()
            if frames.count > index, let frame = frames.dropFirst(index).first(where: { $0.type == type }) {
                return frame
            }
            try await Task.sleep(for: .milliseconds(10))
        }
        XCTFail("Timed out waiting for \(type)")
        throw FakeFailure.closed
    }

    private func incomingKey(_ fixture: PairFixture) throws -> SymmetricKey {
        let stored = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "credentials"))
        let credentials = try JSONDecoder().decode(TestCredentials.self, from: stored)
        let privateKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
        return try CoupleCrypto.key(
            privateKey: privateKey, partner: credentials.partnerPublicKey,
            a: fixture.pubA, b: fixture.pubB)
    }

    private func makeIncomingProfile(_ profile: ProfileContent, fixture: PairFixture) throws -> String {
        try Profiles.seal(profile, key: incomingKey(fixture), sender: fixture.pubA)
    }

    private func openOutgoingProfile(_ frame: RelayFrame, fixture: PairFixture) throws -> ProfileContent {
        let stored = try XCTUnwrap(try fixture.creatorSecrets.data(forKey: "credentials"))
        let credentials = try JSONDecoder().decode(TestCredentials.self, from: stored)
        let privateKey = try P256.KeyAgreement.PrivateKey(rawRepresentation: credentials.privateKey)
        let key = try CoupleCrypto.key(
            privateKey: privateKey, partner: credentials.partnerPublicKey,
            a: fixture.pubA, b: fixture.pubB)
        return try Profiles.open(try XCTUnwrap(frame["box"]), key: key, sender: fixture.pubA)
    }

    private func waitUntil(_ condition: () async -> Bool) async throws {
        for _ in 0..<300 {
            if await condition() { return }
            try await Task.sleep(for: .milliseconds(10))
        }
        XCTFail("Timed out waiting for state")
        throw FakeFailure.closed
    }
}
