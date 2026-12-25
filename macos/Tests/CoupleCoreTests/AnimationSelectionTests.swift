import XCTest

@testable import LittleHeartsCore

final class AnimationSelectionTests: XCTestCase {
    func testFirstAndLaterSelectionsSurviveEncoding() throws {
        var random = SystemRandomNumberGenerator()
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = TimeZone(secondsFromGMT: 0)!
        let date = Date(timeIntervalSince1970: 1_700_000_000)
        var selection = AnimationSelection()
        XCTAssertEqual(selection.select(at: date, calendar: calendar, using: &random), .letter)
        selection = try JSONDecoder().decode(AnimationSelection.self, from: JSONEncoder().encode(selection))
        let later = try XCTUnwrap(selection.select(at: date, calendar: calendar, using: &random))
        XCTAssertTrue(selection.randomSet.contains(later))
        XCTAssertNotEqual(selection.select(at: date, calendar: calendar, using: &random), later)
        XCTAssertEqual(
            selection.select(at: date.addingTimeInterval(86400), calendar: calendar, using: &random), .letter)
    }

    func testNoneAndSingleStyle() {
        var random = SystemRandomNumberGenerator()
        let date = Date()
        var selection = AnimationSelection(first: nil, randomSet: [])
        XCTAssertNil(selection.select(at: date, using: &random))
        XCTAssertNil(selection.select(at: date, using: &random))
        selection.randomSet = [.draw]
        XCTAssertEqual(selection.select(at: date, using: &random), .draw)
        XCTAssertEqual(selection.select(at: date, using: &random), .draw)
    }
}
