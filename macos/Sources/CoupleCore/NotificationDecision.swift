import Foundation

public struct NotificationPreferences: Sendable, Equatable {
    public var enabled: Bool
    public var sound: Bool
    public var hideMessage: Bool
    public var hidePartnerName: Bool
    public var fullQuiet: Bool

    public init(enabled: Bool = false, sound: Bool = true, hideMessage: Bool = false,
                hidePartnerName: Bool = false, fullQuiet: Bool = false) {
        self.enabled = enabled
        self.sound = sound
        self.hideMessage = hideMessage
        self.hidePartnerName = hidePartnerName
        self.fullQuiet = fullQuiet
    }
}

public struct NotificationDecision: Sendable, Equatable {
    public let title: String
    public let body: String
    public let avatar: String?
    public let sound: Bool

    /// Builds the user-visible parts of a notification without depending on macOS APIs.
    public static func make(message: String, partnerName: String, partnerAvatar: String?,
                            preferences: NotificationPreferences) -> NotificationDecision? {
        guard preferences.enabled, !preferences.fullQuiet else { return nil }
        return NotificationDecision(title: preferences.hidePartnerName ? "Little Hearts" : partnerName,
                                    body: preferences.hideMessage ? "New message" : message,
                                    avatar: preferences.hidePartnerName ? nil : partnerAvatar,
                                    sound: preferences.sound)
    }
}
