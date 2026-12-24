import XCTest
@testable import LittleHeartsCore

final class DefaultNameTests: XCTestCase {
    func testDefaultNames() {
        XCTAssertEqual(MessageContent.defaultName(buildSuffix: " (worktree: about-you)", hostname: "host.local"), "Mac@about-you")
        XCTAssertEqual(MessageContent.defaultName(buildSuffix: " (dev)", hostname: "host.local"), "host")
        XCTAssertEqual(MessageContent.defaultName(buildSuffix: "", hostname: ""), "Mac")
        let longName = MessageContent.defaultName(buildSuffix: " (worktree: \(String(repeating: "a", count: 40)))", hostname: "host")
        XCTAssertEqual(longName.count, 24)
        XCTAssertNotNil(MessageContent.normalizedName(longName))
        XCTAssertNotNil(MessageContent.normalizedName(MessageContent.defaultName(buildSuffix: "", hostname: "bad\nname.local")))
    }
}
