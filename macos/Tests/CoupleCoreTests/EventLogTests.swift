import Foundation
import XCTest
import LittleHeartsCore

final class EventLogTests: XCTestCase {
    func testLogDropsOldestLinesAtCapAndRejectsUntrustedValues() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let log = try FileEventLog(profile: "one", directory: directory)
        for _ in 0..<5_000 { log.record("ready", id: nil) }
        log.record("error", id: nil)
        log.record("message_sent", id: "not-a-uuid secret-token")
        log.record("anything secret-key", id: nil)
        let data = try log.export()
        XCTAssertLessThanOrEqual(data.count, 200 * 1024)
        let contents = String(decoding: data, as: UTF8.self)
        XCTAssertFalse(contents.contains("secret-token"))
        XCTAssertFalse(contents.contains("secret-key"))
        XCTAssertTrue(contents.contains("ready"))
    }
}
