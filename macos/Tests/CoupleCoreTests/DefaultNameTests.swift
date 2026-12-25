import XCTest

@testable import LittleHeartsCore

final class DefaultNameTests: XCTestCase {
    func testDefaultNames() {
        func name(_ suffix: String, _ full: String, _ user: String) -> String {
            MessageContent.defaultName(buildSuffix: suffix, fullName: full, userName: user)
        }
        XCTAssertEqual(name(" (worktree: about-you)", "Alex Smith", "asmith"), "Mac@about-you")
        XCTAssertEqual(name(" (dev)", "  Alex  Smith ", "asmith"), "Alex")
        XCTAssertEqual(name("", " ", "asmith"), "asmith")
        XCTAssertEqual(name("", "", ""), "Mac")
        let longName = name(" (worktree: \(String(repeating: "a", count: 40)))", "", "")
        XCTAssertEqual(longName.count, 24)
        XCTAssertNotNil(MessageContent.normalizedName(longName))
        XCTAssertNotNil(MessageContent.normalizedName(name("", "bad\u{1}name", "")))
    }

    func testNameNormalizationRejectsBlankAndTrimsTypedNames() {
        XCTAssertNil(MessageContent.normalizedName(""))
        XCTAssertNil(MessageContent.normalizedName(" \n\t "))
        XCTAssertEqual(MessageContent.normalizedName("  Alex  "), "Alex")
    }
}
