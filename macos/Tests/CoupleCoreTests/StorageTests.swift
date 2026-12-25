import Darwin
import XCTest

@testable import LittleHeartsCore

final class StorageTests: XCTestCase {
    func testUnknownSettingsPreserveOtherState() throws {
        let data = Data(
            #"{"theme":"Future","autoClearHours":"invalid","recentEmoji":42,"ownName":"Me","supportId":"ABC"}"#.utf8)
        let state = try JSONDecoder().decode(PersistedClientState.self, from: data)
        XCTAssertEqual(state.theme, .system)
        XCTAssertEqual(state.autoClearHours, 0)
        XCTAssertEqual(state.recentEmoji, [])
        XCTAssertEqual(state.ownName, "Me")
        XCTAssertEqual(state.supportId, "ABC")
    }
    func testStateFilePermissions() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let store = try FileClientStateStore(profile: "permissions", directory: root)
        try store.save(PersistedClientState())
        let attributes = try FileManager.default.attributesOfItem(atPath: store.fileURL.path)
        XCTAssertEqual(
            (attributes[.posixPermissions] as? NSNumber)?.intValue, 0o600, "State file permissions must be 0600")
    }

    /// Files as written by today's app, under their exact names. Do not regenerate with current code.
    func testSavedFilesFromThisVersionStillLoad() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let folder = root.appendingPathComponent("update", isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try Data(#"{"token":"AAEC\/w==","credentials":"e30="}"#.utf8).write(
            to: folder.appendingPathComponent("secrets.json"))
        let saved = #"""
            {"message":{"text":"note","sentAt":10},"messageID":"m1","messageWatermark":10,"messageReceivedAt":11,"partnerProfileAt":12,
             "pending":{"id":"p1","content":{"text":"waiting","sentAt":13},"box":"Ym94"},
             "lastSentMessage":{"text":"sent","sentAt":14},"lastSentID":"s1","lastSentStatus":"held","shownIDs":["m1"],
             "partnerSentAvatar":"🐼","ownAvatar":"🐸","ownName":"Me","partnerNameOverride":"Alex","partnerAvatarOverride":"🐰",
             "partnerSentName":"Ari","partnerName":"Alex","partnerNameComplete":true,"theme":"Dark","autoClearHours":8,
             "recentEmoji":["🐼"],"unlinkPending":true,"pairingUnfinished":true,"supportId":"ABC123"}
            """#
        try Data(saved.utf8).write(to: folder.appendingPathComponent("state.json"))

        let secrets = try FileSecretStore(profile: "update", directory: root)
        XCTAssertEqual(try secrets.data(forKey: "token"), Data([0, 1, 2, 255]), "Saved secrets must survive an update")
        XCTAssertEqual(try secrets.data(forKey: "credentials"), Data("{}".utf8))

        let s = try FileClientStateStore(profile: "update", directory: root).load()
        XCTAssertEqual(s.message, MessageContent(text: "note", sentAt: 10))
        XCTAssertEqual(s.messageID, "m1")
        XCTAssertEqual(s.messageWatermark, 10)
        XCTAssertEqual(s.messageReceivedAt, 11)
        XCTAssertEqual(s.partnerProfileAt, 12)
        XCTAssertEqual(
            s.pending, PendingMessage(id: "p1", content: MessageContent(text: "waiting", sentAt: 13), box: "Ym94"))
        XCTAssertEqual(s.lastSentMessage, MessageContent(text: "sent", sentAt: 14))
        XCTAssertEqual(s.lastSentID, "s1")
        XCTAssertEqual(s.lastSentStatus, .held)
        XCTAssertEqual(s.shownIDs, ["m1"])
        XCTAssertEqual(s.avatar, "🐼")
        XCTAssertEqual(s.ownAvatar, "🐸")
        XCTAssertEqual(s.ownName, "Me")
        XCTAssertEqual(s.partnerNameOverride, "Alex")
        XCTAssertEqual(s.partnerAvatarOverride, "🐰")
        XCTAssertEqual(s.partnerSentName, "Ari")
        XCTAssertTrue(s.partnerNameComplete)
        XCTAssertEqual(s.theme, .dark)
        XCTAssertEqual(s.autoClearHours, 8)
        XCTAssertEqual(s.recentEmoji, ["🐼"])
        XCTAssertTrue(s.unlinkPending)
        XCTAssertTrue(s.pairingUnfinished)
        XCTAssertEqual(s.supportId, "ABC123")
    }

    /// Uses a throwaway profile in the test build's own folder, and removes only that profile.
    func testDefaultFileLocationsStayPut() throws {
        let profile = "location-test-\(UUID().uuidString)"
        let support = try XCTUnwrap(
            FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first)
        let folder = support.appendingPathComponent(
            "io.github.neelapatel.littlehearts-test/\(profile)", isDirectory: true)
        let secrets = try FileSecretStore(profile: profile)
        let state = try FileClientStateStore(profile: profile)
        let log = try FileEventLog(profile: profile)
        defer { try? FileManager.default.removeItem(at: secrets.fileURL.deletingLastPathComponent()) }
        XCTAssertEqual(secrets.fileURL.path, folder.appendingPathComponent("secrets.json").path, "Secrets file moved")
        XCTAssertEqual(state.fileURL.path, folder.appendingPathComponent("state.json").path, "State file moved")
        XCTAssertEqual(log.fileURL.path, folder.appendingPathComponent("events.log").path, "Log file moved")
    }

    /// Release-only values are not compiled into tests, so check the source.
    func testReleaseRelayAndFolderName() throws {
        let sources = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().appendingPathComponent("Sources/CoupleCore")
        let client = try String(contentsOf: sources.appendingPathComponent("Client.swift"), encoding: .utf8)
        let storage = try String(contentsOf: sources.appendingPathComponent("Storage.swift"), encoding: .utf8)
        XCTAssertTrue(
            client.contains(#""wss://littlehearts-relay.neobuilds.workers.dev/ws""#),
            "Release relay must be the encrypted live URL")
        XCTAssertFalse(client.contains(#""ws://"#), "No unencrypted relay URL")
        XCTAssertTrue(storage.contains(#""io.github.neelapatel.littlehearts""#), "Release data folder renamed")
    }

    func testEmptyOverrideSurvivesEncoding() throws {
        var state = PersistedClientState(avatar: "🐱", partnerAvatarOverride: "")
        state = try JSONDecoder().decode(PersistedClientState.self, from: JSONEncoder().encode(state))
        XCTAssertEqual(state.partnerAvatarOverride, "")
        XCTAssertEqual(state.shownPartnerAvatar, "")
        state.partnerAvatarOverride = nil
        XCTAssertEqual(state.shownPartnerAvatar, "🐱")
    }

    func testProfileStateFilesAreSeparateAndPersistState() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "LittleHeartsCoreTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let profileA = try FileClientStateStore(profile: "copy A", directory: root)
        let profileB = try FileClientStateStore(profile: "copy B", directory: root)
        XCTAssertNotEqual(profileA.fileURL, profileB.fileURL)

        let expected = PersistedClientState(
            message: MessageContent(text: "persist me", sentAt: 123),
            messageID: "01234567-89ab-4cde-8f01-23456789abcd",
            partnerProfileAt: 120,
            pending: PendingMessage(
                id: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
                content: MessageContent(text: "pending", sentAt: 456), box: "encrypted"),
            avatar: "fox")
        try profileA.save(expected)
        XCTAssertEqual(try profileA.load(), expected)
        XCTAssertEqual(try profileB.load(), PersistedClientState())
        try profileA.save(PersistedClientState(avatar: "🐱", partnerAvatarOverride: ""))
        let reloaded = try FileClientStateStore(profile: "copy A", directory: root).load()
        XCTAssertEqual(reloaded.partnerAvatarOverride, "")
        XCTAssertEqual(reloaded.shownPartnerAvatar, "")
    }

    func testProfileComponentsAreSafeAndStable() throws {
        XCTAssertNotEqual(StorageProfile.component("copy A"), StorageProfile.component("copy_A"))
        XCTAssertTrue(StorageProfile.component("copy A").hasPrefix("copy_A-"))
        XCTAssertEqual(StorageProfile.component("copy A"), StorageProfile.component("copy A"))
        XCTAssertEqual(StorageProfile.component("copy_A"), "copy_A")
        XCTAssertEqual(StorageProfile.component(""), "default")
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "LittleHeartsSecretPathTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        XCTAssertNotEqual(
            try FileSecretStore(profile: "copy A", directory: root).fileURL,
            try FileSecretStore(profile: "copy_A", directory: root).fileURL)
    }

    func testFileSecretStoreRoundTripPermissionsBackupExclusionAndRemove() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "LittleHeartsSecretTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let store = try FileSecretStore(profile: "private", directory: root)

        XCTAssertNil(try store.data(forKey: "token"))
        try store.set(Data([0, 1, 2, 255]), forKey: "token")
        XCTAssertEqual(try store.data(forKey: "token"), Data([0, 1, 2, 255]))

        let attributes = try FileManager.default.attributesOfItem(atPath: store.fileURL.path)
        XCTAssertEqual((attributes[.posixPermissions] as? NSNumber)?.intValue, 0o600)
        let folderAttributes = try FileManager.default.attributesOfItem(
            atPath: store.fileURL.deletingLastPathComponent().path)
        XCTAssertEqual((folderAttributes[.posixPermissions] as? NSNumber)?.intValue, 0o700)
        let backupMarkerSize = store.fileURL.path.withCString { path in
            "com.apple.metadata:com_apple_backup_excludeItem".withCString { name in
                getxattr(path, name, nil, 0, 0, 0)
            }
        }
        XCTAssertGreaterThan(backupMarkerSize, 0, "The secrets file has the macOS backup exclusion resource value.")

        try store.remove("token")
        XCTAssertNil(try store.data(forKey: "token"))
    }

    func testLinkedCredentialsWithoutUsableBackupDataRemoveOldBackup() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "LittleHeartsSecretBackupTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let store = try FileSecretStore(profile: "backup-removal", directory: root)
        let good = Data(#"{"token":"AQ==","privateKey":"Ag==","partnerPublicKey":"Aw==","role":"creator"}"#.utf8)
        try store.set(good, forKey: "credentials")
        XCTAssertTrue(FileManager.default.fileExists(atPath: store.backupURL.path))

        try store.set(Data("incomplete".utf8), forKey: "credentials")
        XCTAssertFalse(FileManager.default.fileExists(atPath: store.backupURL.path))
    }

    func testSecretProfilesAreSeparateAndCorruptFileThrows() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(
            "LittleHeartsSecretProfiles-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let profileA = try FileSecretStore(profile: "copy A", directory: root)
        let profileB = try FileSecretStore(profile: "copy B", directory: root)
        try profileA.set(Data("A".utf8), forKey: "token")
        XCTAssertEqual(try profileA.data(forKey: "token"), Data("A".utf8))
        XCTAssertNil(try profileB.data(forKey: "token"))

        try Data("not-json".utf8).write(to: profileB.fileURL)
        XCTAssertThrowsError(try profileB.data(forKey: "token"))
        XCTAssertThrowsError(try profileB.set(Data("B".utf8), forKey: "token"))
    }

    func testNewLocalSettingsPersistAndOlderStateGetsDefaults() throws {
        let message = MessageContent(text: "thinking of you", sentAt: 789)
        let value = PersistedClientState(
            message: message, messageReceivedAt: 700,
            lastSentMessage: MessageContent(text: "hello", sentAt: 750),
            lastSentID: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", lastSentStatus: .held,
            avatar: "🐼", partnerName: "Alex", partnerNameComplete: true,
            theme: .dark, autoClearHours: 8, recentEmoji: ["🐼", "🐰"],
            ownAvatar: "🐸", ownName: "Me", partnerAvatarOverride: "🐰", partnerSentName: "Ari")
        let restored = try JSONDecoder().decode(PersistedClientState.self, from: JSONEncoder().encode(value))
        XCTAssertEqual(restored, value)

        let legacyJSON = Data(
            #"{"message":{"text":"old note","sentAt":321},"messageID":"old-id","messageWatermark":321,"pending":null,"shownIDs":[],"avatar":"heart","unlinkPending":false,"supportId":null}"#
                .utf8)
        let legacy = try JSONDecoder().decode(PersistedClientState.self, from: legacyJSON)
        XCTAssertEqual(legacy.message?.text, "old note")
        XCTAssertEqual(legacy.partnerName, "Partner")
        XCTAssertNil(legacy.partnerProfileAt, "Older state files load without a profile timestamp.")
        XCTAssertFalse(legacy.partnerNameComplete)
        XCTAssertEqual(legacy.theme, .system)
        XCTAssertEqual(legacy.autoClearHours, 0)
        XCTAssertNil(legacy.lastSentMessage)
        XCTAssertNil(legacy.avatar, "The old bear fallback means no avatar has been received.")
        XCTAssertNil(legacy.partnerNameOverride)

        let oldCustom = Data(
            #"{"avatar":"🐱","partnerName":"Alex","theme":"Dark","autoClearHours":0,"shownIDs":[]}"#.utf8)
        let migrated = try JSONDecoder().decode(PersistedClientState.self, from: oldCustom)
        XCTAssertEqual(migrated.avatar, "🐱")
        XCTAssertEqual(migrated.partnerNameOverride, "Alex")
        XCTAssertNil(migrated.partnerSentName)
        XCTAssertEqual(migrated.partnerName, "Alex")

        let oldHeart = try JSONDecoder().decode(
            PersistedClientState.self, from: Data(#"{"avatar":"heart","partnerName":"Partner"}"#.utf8))
        XCTAssertNil(oldHeart.avatar)
        XCTAssertNil(oldHeart.partnerNameOverride)
    }
}
