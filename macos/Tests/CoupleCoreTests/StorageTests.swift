import XCTest
@testable import LittleHeartsCore

final class StorageTests: XCTestCase {
    func testEmptyOverrideSurvivesEncoding() throws {
        var state = PersistedClientState(avatar: "🐱", partnerAvatarOverride: "")
        state = try JSONDecoder().decode(PersistedClientState.self, from: JSONEncoder().encode(state))
        XCTAssertEqual(state.partnerAvatarOverride, "")
        XCTAssertEqual(state.shownPartnerAvatar, "")
        state.partnerAvatarOverride = nil
        XCTAssertEqual(state.shownPartnerAvatar, "🐱")
    }

    func testProfileStateFilesAreSeparateAndPersistState() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("LittleHeartsCoreTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let profileA = try FileClientStateStore(profile: "copy A", directory: root)
        let profileB = try FileClientStateStore(profile: "copy B", directory: root)
        XCTAssertNotEqual(profileA.fileURL, profileB.fileURL)

        let expected = PersistedClientState(message: MessageContent(text: "persist me", sentAt: 123),
                                            messageID: "01234567-89ab-4cde-8f01-23456789abcd",
                                            partnerProfileAt: 120,
                                            pending: PendingMessage(id: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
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

    func testProfileComponentsAreSafeAndStable() {
        XCTAssertNotEqual(StorageProfile.component("copy A"), StorageProfile.component("copy_A"))
        XCTAssertTrue(StorageProfile.component("copy A").hasPrefix("copy_A-"))
        XCTAssertEqual(StorageProfile.component("copy A"), StorageProfile.component("copy A"))
        XCTAssertEqual(StorageProfile.component("copy_A"), "copy_A")
        XCTAssertEqual(StorageProfile.component(""), "default")
        XCTAssertNotEqual(KeychainSecretStore(profile: "copy A").service,
                          KeychainSecretStore(profile: "copy_A").service)
    }

    func testNewLocalSettingsPersistAndOlderStateGetsDefaults() throws {
        let message = MessageContent(text: "thinking of you", sentAt: 789)
        let value = PersistedClientState(message: message, messageReceivedAt: 700,
                                         lastSentMessage: MessageContent(text: "hello", sentAt: 750),
                                         lastSentID: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", lastSentStatus: .held,
                                         avatar: "🐼", partnerName: "Alex", partnerNameComplete: true,
                                         theme: .dark, autoClearHours: 8, recentEmoji: ["🐼", "🐰"],
                                         ownAvatar: "🐸", ownName: "Me", partnerAvatarOverride: "🐰", partnerSentName: "Ari")
        let restored = try JSONDecoder().decode(PersistedClientState.self, from: JSONEncoder().encode(value))
        XCTAssertEqual(restored, value)

        let legacyJSON = Data(#"{"message":{"text":"old note","sentAt":321},"messageID":"old-id","messageWatermark":321,"pending":null,"shownIDs":[],"avatar":"heart","unlinkPending":false,"supportId":null}"#.utf8)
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

        let oldCustom = Data(#"{"avatar":"🐱","partnerName":"Alex","theme":"Dark","autoClearHours":0,"shownIDs":[]}"#.utf8)
        let migrated = try JSONDecoder().decode(PersistedClientState.self, from: oldCustom)
        XCTAssertEqual(migrated.avatar, "🐱")
        XCTAssertEqual(migrated.partnerNameOverride, "Alex")
        XCTAssertNil(migrated.partnerSentName)
        XCTAssertEqual(migrated.partnerName, "Alex")

        let oldHeart = try JSONDecoder().decode(PersistedClientState.self, from: Data(#"{"avatar":"heart","partnerName":"Partner"}"#.utf8))
        XCTAssertNil(oldHeart.avatar)
        XCTAssertNil(oldHeart.partnerNameOverride)
    }
}
