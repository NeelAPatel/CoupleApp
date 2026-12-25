import AppKit
import LittleHeartsCore
@preconcurrency import UserNotifications

@MainActor
final class NotificationService: NSObject, UNUserNotificationCenterDelegate {
    private static let profile = StorageProfile.component(
        ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
    private static let identity = Bundle.main.bundleIdentifier ?? AppStorageIdentity.bundleIdentifier
    static var messageIdentifier: String { "\(identity).partner-message.\(profile)" }
    static var testIdentifier: String { "\(identity).test.\(profile)" }
    private static var legacyMessageIdentifier: String { "little-hearts-partner-message.\(profile)" }
    private static var legacyTestIdentifier: String { "little-hearts-test.\(profile)" }

    var onOpenPanel: (() -> Void)?
    var isPanelOpen: (() -> Bool)?
    var isPrivateMode: (() -> Bool)?
    var onPermissionChanged: ((Bool) -> Void)?

    private var center: UNUserNotificationCenter?
    private var generation = 0

    /// UNUserNotificationCenter.current() requires a real app bundle on macOS.
    func configure() {
        guard Bundle.main.bundleURL.pathExtension == "app" else { return }
        let center = UNUserNotificationCenter.current()
        center.delegate = self
        self.center = center
        refreshAuthorization()
    }

    func refreshAuthorization() {
        guard let center else { return }
        Task { @MainActor [weak self] in
            let settings = await center.notificationSettings()
            let available = settings.authorizationStatus == .authorized && settings.alertSetting == .enabled
            self?.onPermissionChanged?(available)
        }
    }

    func requestAuthorization(completion: ((Bool) -> Void)? = nil) {
        guard let center else {
            completion?(false)
            return
        }
        Task { @MainActor [weak self] in
            do {
                let granted = try await center.requestAuthorization(options: [.alert, .sound])
                let settings = await center.notificationSettings()
                let available =
                    granted && settings.authorizationStatus == .authorized
                    && settings.alertSetting == .enabled
                self?.onPermissionChanged?(available)
                completion?(available)
            } catch {
                self?.onPermissionChanged?(false)
                completion?(false)
            }
        }
    }

    func deliverMessage(id: String, decision: NotificationDecision) {
        guard isPrivateMode?() != true, isPanelOpen?() != true else { return }
        deliver(identifier: Self.messageIdentifier, messageID: id, decision: decision)
    }

    func deliverTest(preferences: NotificationPreferences, partnerName: String, partnerAvatar: String?) {
        guard isPrivateMode?() != true else { return }
        guard
            let decision = NotificationDecision.make(
                message: "Thinking of you", partnerName: partnerName,
                partnerAvatar: partnerAvatar, preferences: preferences)
        else { return }
        let deliveryGeneration = generation
        requestAuthorization { [weak self] available in
            guard available, self?.generation == deliveryGeneration else { return }
            self?.deliver(identifier: Self.testIdentifier, messageID: nil, decision: decision)
        }
    }

    func removeMessage() {
        let identifiers = Self.identifiers(messageOnly: true)
        center?.removePendingNotificationRequests(withIdentifiers: identifiers)
        center?.removeDeliveredNotifications(withIdentifiers: identifiers)
    }

    func removeAllLittleHeartsNotifications() {
        generation += 1
        let identifiers = Self.identifiers(messageOnly: false)
        center?.removePendingNotificationRequests(withIdentifiers: identifiers)
        center?.removeDeliveredNotifications(withIdentifiers: identifiers)
    }

    private static func identifiers(messageOnly: Bool) -> [String] {
        var values = [messageIdentifier]
        if AppStorageIdentity.isRelease { values.append(legacyMessageIdentifier) }
        if !messageOnly {
            values.append(testIdentifier)
            if AppStorageIdentity.isRelease { values.append(legacyTestIdentifier) }
        }
        return values
    }

    nonisolated func userNotificationCenter(
        _ center: UNUserNotificationCenter, willPresent notification: UNNotification,
        withCompletionHandler completionHandler: @escaping (UNNotificationPresentationOptions) -> Void
    ) {
        completionHandler([.banner, .list, .sound])
    }

    nonisolated func userNotificationCenter(
        _ center: UNUserNotificationCenter, didReceive response: UNNotificationResponse,
        withCompletionHandler completionHandler: @escaping () -> Void
    ) {
        completionHandler()
        Task { @MainActor [weak self] in self?.onOpenPanel?() }
    }

    private func deliver(identifier: String, messageID: String?, decision: NotificationDecision) {
        guard isPrivateMode?() != true, let center else { return }
        let deliveryGeneration = generation
        Task { @MainActor [weak self] in
            let settings = await center.notificationSettings()
            let available = settings.authorizationStatus == .authorized && settings.alertSetting == .enabled
            guard let self else { return }
            self.onPermissionChanged?(available)
            guard available, self.generation == deliveryGeneration, self.isPrivateMode?() != true,
                self.isPanelOpen?() != true
            else { return }
            let content = UNMutableNotificationContent()
            content.title = decision.title
            content.body = decision.body
            content.sound = .default  // Mac settings can turn sound off.
            if let messageID { content.userInfo = ["messageID": messageID] }
            if let avatar = decision.avatar, let attachment = self.avatarAttachment(avatar, identifier: identifier) {
                content.attachments = [attachment]
            }
            center.removePendingNotificationRequests(withIdentifiers: [identifier])
            center.removeDeliveredNotifications(withIdentifiers: [identifier])
            do {
                try await center.add(UNNotificationRequest(identifier: identifier, content: content, trigger: nil))
            } catch {
                self.onPermissionChanged?(false)
            }
        }
    }

    private func avatarAttachment(_ emoji: String, identifier: String) -> UNNotificationAttachment? {
        let profile = StorageProfile.component(ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
        let folder = FileManager.default.urls(for: .cachesDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
            .appendingPathComponent("NotificationFaces/\(profile)", isDirectory: true)
        do {
            try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            let image = NSImage(size: NSSize(width: 128, height: 128))
            image.lockFocus()
            if emoji.isEmpty {
                defaultAvatarImage()?.draw(in: NSRect(x: 20, y: 20, width: 88, height: 88))
            } else {
                let attributes: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: 88)]
                let text = (emoji == "heart" ? "❤️" : emoji) as NSString
                let size = text.size(withAttributes: attributes)
                text.draw(
                    at: NSPoint(x: (128 - size.width) / 2, y: (128 - size.height) / 2), withAttributes: attributes)
            }
            image.unlockFocus()
            guard let tiff = image.tiffRepresentation,
                let bitmap = NSBitmapImageRep(data: tiff),
                let png = bitmap.representation(using: .png, properties: [:])
            else { return nil }
            let url = folder.appendingPathComponent("\(identifier).png")
            try png.write(to: url, options: .atomic)
            return try UNNotificationAttachment(identifier: "partner-avatar", url: url)
        } catch {
            return nil
        }
    }
}
