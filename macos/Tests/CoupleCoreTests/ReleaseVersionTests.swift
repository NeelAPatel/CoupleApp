import XCTest

@testable import LittleHeartsCore

final class ReleaseVersionTests: XCTestCase {
    func testComparesReleaseTagsNumerically() {
        XCTAssertEqual(ReleaseVersionComparison.isNewerRelease(tagName: "v1.0.1", than: "1.0.0"), true)
        XCTAssertEqual(ReleaseVersionComparison.isNewerRelease(tagName: "v1.1.0", than: "1.0.9"), true)
        XCTAssertEqual(ReleaseVersionComparison.isNewerRelease(tagName: "v2.0.0", than: "1.99.99"), true)
    }

    func testSameAndOlderReleasesAreNotNewer() {
        XCTAssertEqual(ReleaseVersionComparison.isNewerRelease(tagName: "v1.0.0", than: "1.0.0"), false)
        XCTAssertEqual(ReleaseVersionComparison.isNewerRelease(tagName: "v0.9.99", than: "1.0.0"), false)
    }

    func testMalformedVersionsAreRejected() {
        XCTAssertNil(ReleaseVersionComparison.isNewerRelease(tagName: "1.0.1", than: "1.0.0"))
        XCTAssertNil(ReleaseVersionComparison.isNewerRelease(tagName: "v1.0", than: "1.0.0"))
        XCTAssertNil(ReleaseVersionComparison.isNewerRelease(tagName: "v1.0.0-beta", than: "1.0.0"))
        XCTAssertNil(ReleaseVersionComparison.isNewerRelease(tagName: "v1.0.0", than: "development"))
    }
}
