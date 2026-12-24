import Foundation

public struct NotificationPreferences: Sendable, Equatable {
    public var enabled: Bool
    public var hideMessage: Bool
    public var hidePartnerName: Bool

    public init(enabled: Bool = false, hideMessage: Bool = false, hidePartnerName: Bool = false) {
        self.enabled = enabled
        self.hideMessage = hideMessage
        self.hidePartnerName = hidePartnerName
    }
}

public struct NotificationDecision: Sendable, Equatable {
    public let title: String
    public let body: String
    public let avatar: String?

    /// Builds the user-visible parts of a notification without depending on macOS APIs.
    public static func make(message: String, partnerName: String, partnerAvatar: String?,
                            preferences: NotificationPreferences) -> NotificationDecision? {
        guard preferences.enabled else { return nil }
        return NotificationDecision(title: preferences.hidePartnerName ? "Your partner" : partnerName,
                                    body: preferences.hideMessage ? "wants to say something!" : message,
                                    avatar: preferences.hidePartnerName ? nil : (partnerAvatar ?? ""))
    }
}
