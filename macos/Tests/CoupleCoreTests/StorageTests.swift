import XCTest
@testable import LittleHeartsCore

final class StorageTests: XCTestCase {
    func testProfileStateFilesAreSeparateAndPersistState() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("LittleHeartsCoreTests-\(UUID().uuidString)", isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let profileA = try FileClientStateStore(profile: "copy A", directory: root)
        let profileB = try FileClientStateStore(profile: "copy B", directory: root)
        XCTAssertNotEqual(profileA.fileURL, profileB.fileURL)

        let expected = PersistedClientState(message: MessageContent(text: "persist me", sentAt: 123),
                                            messageID: "01234567-89ab-4cde-8f01-23456789abcd",
                                            pending: PendingMessage(id: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
                                                                    content: MessageContent(text: "pending", sentAt: 456), box: "encrypted"),
                                            avatar: "fox")
        try profileA.save(expected)
        XCTAssertEqual(try profileA.load(), expected)
        XCTAssertEqual(try profileB.load(), PersistedClientState())
    }

    func testProfileComponentsAreSafeAndStable() {
        XCTAssertEqual(StorageProfile.component("copy A"), "copy_A")
        XCTAssertEqual(StorageProfile.component("copy_A"), "copy_A")
        XCTAssertEqual(StorageProfile.component(""), "default")
    }
}
