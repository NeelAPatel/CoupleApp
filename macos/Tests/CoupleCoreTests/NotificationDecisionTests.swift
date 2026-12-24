import XCTest
@testable import LittleHeartsCore

final class NotificationDecisionTests: XCTestCase {
    func testNotificationsStartOffAndFullQuietSuppressesDecision() {
        XCTAssertNil(NotificationDecision.make(message: "Hello", partnerName: "Alex", partnerAvatar: "🐱",
                                               preferences: NotificationPreferences()))

        let quiet = NotificationPreferences(enabled: true, fullQuiet: true)
        XCTAssertNil(NotificationDecision.make(message: "Hello", partnerName: "Alex", partnerAvatar: "🐱",
                                               preferences: quiet))
    }

    func testUsesMessageNameAvatarAndSoundByDefaultWhenEnabled() throws {
        let result = try XCTUnwrap(NotificationDecision.make(
            message: "Thinking of you", partnerName: "Alex", partnerAvatar: "🐱",
            preferences: NotificationPreferences(enabled: true)))

        XCTAssertEqual(result.title, "Alex")
        XCTAssertEqual(result.body, "Thinking of you")
        XCTAssertEqual(result.avatar, "🐱")
        XCTAssertTrue(result.sound)
    }

    func testHideSwitchesUseGenericTitleAndBodyAndRemoveAvatar() throws {
        let preferences = NotificationPreferences(enabled: true, sound: false,
                                                  hideMessage: true, hidePartnerName: true)
        let result = try XCTUnwrap(NotificationDecision.make(message: "Private text", partnerName: "Alex",
                                                             partnerAvatar: "🐱", preferences: preferences))

        XCTAssertEqual(result.title, "Little Hearts")
        XCTAssertEqual(result.body, "New message")
        XCTAssertNil(result.avatar)
        XCTAssertFalse(result.sound)
    }
}
