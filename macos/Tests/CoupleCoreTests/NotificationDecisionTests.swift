import XCTest

@testable import LittleHeartsCore

final class NotificationDecisionTests: XCTestCase {
    func testNoAvatarUsesIconUnlessNameHidden() throws {
        var preferences = NotificationPreferences()
        preferences.enabled = true
        XCTAssertEqual(
            NotificationDecision.make(
                message: "Hi", partnerName: "Partner", partnerAvatar: nil, preferences: preferences)?.avatar, "")
        preferences.hidePartnerName = true
        XCTAssertNil(
            NotificationDecision.make(
                message: "Hi", partnerName: "Partner", partnerAvatar: nil, preferences: preferences)?.avatar)
    }

    func testNotificationsStartOff() {
        XCTAssertNil(
            NotificationDecision.make(
                message: "Hello", partnerName: "Alex", partnerAvatar: "🐱",
                preferences: NotificationPreferences()))
    }

    func testUsesMessageNameAvatarByDefaultWhenEnabled() throws {
        let result = try XCTUnwrap(
            NotificationDecision.make(
                message: "Thinking of you", partnerName: "Alex", partnerAvatar: "🐱",
                preferences: NotificationPreferences(enabled: true)))

        XCTAssertEqual(result.title, "Alex")
        XCTAssertEqual(result.body, "Thinking of you")
        XCTAssertEqual(result.avatar, "🐱")
    }

    func testHideSwitchesUseGenericTitleAndBodyAndRemoveAvatar() throws {
        let preferences = NotificationPreferences(enabled: true, hideMessage: true, hidePartnerName: true)
        let result = try XCTUnwrap(
            NotificationDecision.make(
                message: "Private text", partnerName: "Alex",
                partnerAvatar: "🐱", preferences: preferences))

        XCTAssertEqual(result.title, "Your partner")
        XCTAssertEqual(result.body, "wants to say something!")
        XCTAssertNil(result.avatar)
    }
}
