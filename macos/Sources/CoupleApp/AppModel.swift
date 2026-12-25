import AppKit
import Combine
import Foundation
import LittleHeartsCore
import ServiceManagement
import SwiftUI
import UniformTypeIdentifiers

@MainActor
final class AppModel: ObservableObject {
    @Published private(set) var state = CoupleUIState()
    @Published var screen: PanelScreen = .firstRun
    @Published var codeInput = ""
    @Published var menuBarIconOnly = UserDefaults.standard.bool(forKey: AppModel.menuBarKey) {
        didSet { UserDefaults.standard.set(menuBarIconOnly, forKey: Self.menuBarKey) }
    }
    @Published var privateMode = UserDefaults.standard.bool(forKey: AppModel.privateModeKey) {
        didSet {
            UserDefaults.standard.set(privateMode, forKey: Self.privateModeKey)
            if privateMode != oldValue { onPrivateModeChanged?(privateMode) }
        }
    }
    @Published var menuBarCircleEnabled =
        UserDefaults.standard.object(forKey: AppModel.menuBarCircleEnabledKey) as? Bool ?? true
    {
        didSet { UserDefaults.standard.set(menuBarCircleEnabled, forKey: Self.menuBarCircleEnabledKey) }
    }
    @Published var menuBarCircleColor = AppModel.loadMenuBarCircleColor() {
        didSet { UserDefaults.standard.set(Self.colorHex(menuBarCircleColor), forKey: Self.menuBarCircleColorKey) }
    }
    static let menuBarWidthOptions = Array(stride(from: 10, through: 30, by: 2))
    @Published var menuBarWidthLimit = AppModel.normalizedMenuBarWidth(
        UserDefaults.standard.object(forKey: AppModel.menuBarWidthKey) as? Int ?? 30
    ) {
        didSet {
            let normalized = Self.normalizedMenuBarWidth(menuBarWidthLimit)
            if normalized != menuBarWidthLimit { menuBarWidthLimit = normalized }
            UserDefaults.standard.set(normalized, forKey: Self.menuBarWidthKey)
        }
    }
    @Published var showInDock = UserDefaults.standard.bool(forKey: AppModel.showInDockKey) {
        didSet { UserDefaults.standard.set(showInDock, forKey: Self.showInDockKey) }
    }
    @Published var notificationsEnabled = UserDefaults.standard.bool(forKey: AppModel.notificationsEnabledKey) {
        didSet {
            UserDefaults.standard.set(notificationsEnabled, forKey: Self.notificationsEnabledKey)
            if notificationsEnabled != oldValue { onNotificationsEnabledChanged?(notificationsEnabled) }
        }
    }
    @Published var hideNotificationMessage = UserDefaults.standard.bool(forKey: AppModel.hideNotificationMessageKey) {
        didSet { UserDefaults.standard.set(hideNotificationMessage, forKey: Self.hideNotificationMessageKey) }
    }
    @Published var hideNotificationPartnerName = UserDefaults.standard.bool(
        forKey: AppModel.hideNotificationPartnerNameKey)
    {
        didSet { UserDefaults.standard.set(hideNotificationPartnerName, forKey: Self.hideNotificationPartnerNameKey) }
    }
    @Published private(set) var notificationPermissionMessage: String?
    @Published var animationSelection: AnimationSelection = {
        guard let data = UserDefaults.standard.data(forKey: AppModel.animationSelectionKey),
            let saved = try? JSONDecoder().decode(AnimationSelection.self, from: data)
        else {
            return AnimationSelection()
        }
        return saved
    }()
    {
        didSet {
            if let data = try? JSONEncoder().encode(animationSelection) {
                UserDefaults.standard.set(data, forKey: Self.animationSelectionKey)
            }
        }
    }
    private static let profileSuffix = StorageProfile.component(
        ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
    private static let menuBarKey = "menuBarIconOnly." + profileSuffix
    private static let privateModeKey = "privateMode." + profileSuffix
    private static let menuBarCircleEnabledKey = "menuBarCircleEnabled." + profileSuffix
    private static let menuBarCircleColorKey = "menuBarCircleColor." + profileSuffix
    private static let menuBarWidthKey = "menuBarWidthLimit." + profileSuffix
    private static let showInDockKey = "showInDock." + profileSuffix
    private static let animationSelectionKey = "animationSelection." + profileSuffix
    private static let notificationsEnabledKey = "notificationsEnabled." + profileSuffix
    private static let hideNotificationMessageKey = "hideNotificationMessage." + profileSuffix
    private static let hideNotificationPartnerNameKey = "hideNotificationPartnerName." + profileSuffix
    private static let startAtLoginChoiceKey = "startAtLoginChoice." + profileSuffix
    private static let lastRunVersionKey = "lastRunVersion." + profileSuffix
    @Published var draft = ""
    @Published private(set) var isConfirmingPair = false
    @Published var profileNameDraft = ""
    @Published var profileAvatarDraft: String?
    @Published var ownNameDraft = ""
    @Published var ownAvatarDraft: String?
    @Published var ownProfileNameDraft = ""
    @Published var ownProfileAvatarDraft: String?
    @Published private(set) var usingPartnerNameDraft = false
    @Published private(set) var usingPartnerAvatarDraft = false
    @Published var actionError: String?
    @Published private(set) var startsAtLogin = AppStorageIdentity.supportsLoginItem && AppModel.loginServiceEnabled
    @Published private(set) var updateMessage: String?
    @Published private(set) var showReleaseLink = false
    @Published private(set) var isCheckingForUpdates = false

    let client: Client
    var onOpenSettings: (() -> Void)?
    var onPrivateModeChanged: ((Bool) -> Void)?
    var onIncomingAnimation: ((MessageAnimation) -> Void)?
    var onTestAnimation: ((MessageAnimation) -> Void)?
    var onNotificationsEnabledChanged: ((Bool) -> Void)?
    var onNotificationTest: (() -> Void)?
    var onIncomingNotification: ((String, NotificationDecision) -> Void)?
    var onRemoveMessageNotification: (() -> Void)?
    var onClearStaleNotifications: (() -> Void)?
    var onUnlinked: (() -> Void)?
    var onUninstall: ((Bool) -> Void)?
    var onRefreshNotificationAuthorization: (() -> Void)?
    private var isStarted = false
    private var receivedInitialSnapshot = false
    private var lastHandledIncomingMessageID: String?
    private var handledIncomingMessageIDs: Set<String> = []
    private var partnerNameBeforeUse: String?
    private var partnerAvatarBeforeUse: String?
    private var partnerReceivedNameDraft: String?
    private var partnerReceivedAvatarDraft: String?

    static func normalizedMenuBarWidth(_ value: Int) -> Int {
        let clamped = min(max(value, menuBarWidthOptions.first ?? 10), menuBarWidthOptions.last ?? 30)
        return menuBarWidthOptions.min { abs($0 - clamped) < abs($1 - clamped) } ?? 30
    }

    private static func loadMenuBarCircleColor() -> Color {
        guard let hex = UserDefaults.standard.string(forKey: menuBarCircleColorKey), hex.count == 6,
            let value = UInt32(hex, radix: 16)
        else { return AppPalette.accent }
        return Color(
            .sRGB, red: Double((value >> 16) & 0xff) / 255, green: Double((value >> 8) & 0xff) / 255,
            blue: Double(value & 0xff) / 255, opacity: 1)
    }

    private static func colorHex(_ color: Color) -> String {
        let rgb = NSColor(color).usingColorSpace(.sRGB) ?? NSColor(AppPalette.accent)
        return String(
            format: "%02X%02X%02X", Int((rgb.redComponent * 255).rounded()), Int((rgb.greenComponent * 255).rounded()),
            Int((rgb.blueComponent * 255).rounded()))
    }

    var notificationPreferences: NotificationPreferences {
        NotificationPreferences(
            enabled: notificationsEnabled, hideMessage: hideNotificationMessage,
            hidePartnerName: hideNotificationPartnerName)
    }

    func sendTestNotification() { onNotificationTest?() }

    func testAnimation(_ animation: MessageAnimation) { onTestAnimation?(animation) }

    func setNotificationPermission(available: Bool) {
        notificationPermissionMessage = available ? nil : "macOS has notifications off."
    }

    init(client: Client) {
        self.client = client
        configureInitialStartAtLogin()
    }

    func start() {
        guard !isStarted else { return }
        isStarted = true
        Task {
            let updates = await client.updates()
            await client.start()
            for await snapshot in updates { receive(snapshot) }
        }
    }

    func receive(_ snapshot: CoupleUIState) {
        let previous = state
        state = snapshot
        refreshPartnerDrafts(from: previous)
        if !previous.unlinkPending && snapshot.unlinkPending || previous.isPaired && !snapshot.isPaired
            || previous.pairingRole != nil && snapshot.pairingRole == nil && !snapshot.isPaired
        {
            clearPairingDrafts()
        }
        if !receivedInitialSnapshot {
            receivedInitialSnapshot = true
            lastHandledIncomingMessageID = snapshot.messageID
            if let id = snapshot.messageID { rememberIncomingMessageID(id) }
            if !snapshot.isPaired { onClearStaleNotifications?() }
            onRefreshNotificationAuthorization?()
        } else if snapshot.messageID != lastHandledIncomingMessageID {
            if let id = snapshot.messageID {
                lastHandledIncomingMessageID = id
                if !handledIncomingMessageIDs.contains(id) {
                    rememberIncomingMessageID(id)
                    var random = SystemRandomNumberGenerator()
                    let animation = animationSelection.select(using: &random)
                    if let animation, !privateMode { onIncomingAnimation?(animation) }
                    if let message = snapshot.message,
                        !privateMode,
                        let decision = NotificationDecision.make(
                            message: message.text, partnerName: snapshot.partnerName,
                            partnerAvatar: snapshot.avatar,
                            preferences: notificationPreferences)
                    {
                        onIncomingNotification?(id, decision)
                    }
                }
            } else {
                lastHandledIncomingMessageID = nil
                onRemoveMessageNotification?()
            }
        }
        if previous.isPaired && !snapshot.isPaired {
            onRemoveMessageNotification?()
            onUnlinked?()
        }
        if snapshot.error == "Code not valid" {
            screen = .codeNotValid
        } else if !previous.isPaired && snapshot.isPaired {
            isConfirmingPair = false
            if snapshot.partnerNameComplete {
                screen = .paired
            } else {
                prepareAboutYou()
                screen = .namePartner
            }
        } else if screen == .namePartner && snapshot.isPaired && snapshot.partnerNameComplete {
            screen = .paired
        } else if previous.isPaired && !snapshot.isPaired {
            isConfirmingPair = false
            screen = .firstRun
        } else if previous.pairingRole != nil && snapshot.pairingRole == nil && !snapshot.isPaired {
            isConfirmingPair = false
            screen = .firstRun
        } else if let role = snapshot.pairingRole {
            if !snapshot.pairingEmojis.isEmpty {
                screen = .confirmPair
            } else if role == .creator {
                if snapshot.pairingCode != nil { screen = .yourCode } else if screen != .yourCode { screen = .waiting }
            } else if screen != .enterCode {
                screen = .waiting
            }
        }
    }

    private func rememberIncomingMessageID(_ id: String) {
        handledIncomingMessageIDs.insert(id)
    }

    func createPairing() {
        guard !state.cancelPending else { return }
        actionError = nil
        screen = .waiting
        perform { try await self.client.createPairing() }
    }

    func refreshPairing() {
        actionError = nil
        screen = .yourCode
        perform { try await self.client.createPairing() }
    }

    func enterCode() {
        guard !state.cancelPending else { return }
        codeInput = ""
        actionError = nil
        screen = .enterCode
    }

    func updateCodeInput(_ value: String) {
        let alphabet = Set("ABCDEFGHJKMNPQRSTUVWXYZ23456789")
        codeInput = String(value.uppercased().filter { alphabet.contains($0) }.prefix(6))
    }

    func joinPairing() {
        actionError = nil
        screen = .waiting
        perform {
            do { try await self.client.joinPairing(code: self.codeInput) } catch ClientCommandError.invalidCode {
                self.screen = .codeNotValid
            }
        }
    }

    func confirmPairing() {
        isConfirmingPair = true
        perform {
            do { try await self.client.confirmPairing() } catch {
                self.isConfirmingPair = false
                throw error
            }
        }
    }

    func cancelPairing() {
        isConfirmingPair = false
        clearPairingDrafts()
        perform {
            try await self.client.cancelPairing()
            self.screen = .firstRun
        }
    }

    func sendDraft() {
        let text = draft.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !text.isEmpty, text.count <= 150 else { return }
        perform {
            try await self.client.send(text)
            self.draft = ""
        }
    }

    func clearPartnerMessage() { perform { try await self.client.clearMessage() } }

    /// The partner can change their name or emoji while the editor is open.
    private func refreshPartnerDrafts(from previous: CoupleUIState) {
        if state.partnerSentName != previous.partnerSentName {
            let firstName =
                previous.partnerSentName == nil && state.partnerNameOverride == nil
                && profileNameDraft.isEmpty
            if firstName { usingPartnerNameDraft = true }
            if usingPartnerNameDraft { profileNameDraft = state.partnerSentName ?? "" }
            if partnerNameBeforeUse == (previous.partnerSentName ?? "") {
                partnerNameBeforeUse = state.partnerSentName ?? ""
            }
            partnerReceivedNameDraft = state.partnerSentName
        }
        if state.partnerSentAvatar != previous.partnerSentAvatar {
            if partnerAvatarBeforeUse == (previous.partnerSentAvatar ?? "") {
                partnerAvatarBeforeUse = state.partnerSentAvatar ?? ""
            }
            partnerReceivedAvatarDraft = state.partnerSentAvatar
            if usingPartnerAvatarDraft { profileAvatarDraft = state.partnerSentAvatar }
        }
    }

    func beginProfileEdit() {
        profileNameDraft = state.partnerNameOverride ?? state.partnerSentName ?? ""
        profileAvatarDraft = state.partnerAvatarOverride
        partnerReceivedNameDraft = state.partnerSentName
        partnerReceivedAvatarDraft = state.partnerSentAvatar
        partnerNameBeforeUse = profileNameDraft
        partnerAvatarBeforeUse = profileAvatarDraft ?? partnerReceivedAvatarDraft ?? ""
        usingPartnerNameDraft = state.partnerNameOverride == nil && state.partnerSentName != nil
        usingPartnerAvatarDraft = state.partnerAvatarOverride == nil
    }

    private func prepareAboutYou() {
        ownNameDraft = skipProfileName
        ownAvatarDraft = nil
    }

    func beginYourProfileEdit() {
        ownProfileNameDraft = state.ownName ?? ""
        ownProfileAvatarDraft = state.ownAvatar
        actionError = nil
    }

    func updateOwnProfileName(_ value: String) {
        ownProfileNameDraft = String(value.prefix(24))
    }

    func updateOwnProfileAvatar(_ emoji: String) {
        guard MessageContent.validAvatar(emoji), emoji.unicodeScalars.contains(where: { $0.properties.isEmoji }) else {
            return
        }
        ownProfileAvatarDraft = emoji
    }

    func removeOwnAvatar() {
        ownProfileAvatarDraft = ""
    }

    func removePartnerAvatar() {
        usingPartnerAvatarDraft = false
        profileAvatarDraft = ""
    }

    func cancelYourProfileEdit() {
        ownProfileNameDraft = state.ownName ?? ""
        ownProfileAvatarDraft = state.ownAvatar
    }

    func saveYourProfile() {
        guard let name = MessageContent.normalizedName(ownProfileNameDraft) else { return }
        let avatar = ownProfileAvatarDraft
        let currentAvatar = state.ownAvatar
        perform {
            try await self.client.completeOwnProfile(name: name, avatar: avatar)
            if (avatar ?? "") != (currentAvatar ?? ""), let avatar, !avatar.isEmpty {
                try await self.client.recordRecentEmoji(avatar)
            }
        }
    }

    func updatePartnerNameDraft(_ value: String) {
        guard value != profileNameDraft else { return }
        profileNameDraft = String(value.prefix(24))
        usingPartnerNameDraft = false
    }

    func updatePartnerAvatarDraft(_ emoji: String) {
        guard MessageContent.validAvatar(emoji), emoji.unicodeScalars.contains(where: { $0.properties.isEmoji }) else {
            return
        }
        profileAvatarDraft = emoji
        usingPartnerAvatarDraft = false
    }

    func setUsePartnerName(_ use: Bool) {
        guard use != usingPartnerNameDraft else { return }
        if use {
            partnerNameBeforeUse = profileNameDraft
            usingPartnerNameDraft = true
            profileNameDraft = partnerReceivedNameDraft ?? ""
        } else {
            usingPartnerNameDraft = false
            profileNameDraft = partnerNameBeforeUse ?? ""
        }
    }

    func setUsePartnerAvatar(_ use: Bool) {
        guard use != usingPartnerAvatarDraft else { return }
        if use {
            partnerAvatarBeforeUse = profileAvatarDraft
            usingPartnerAvatarDraft = true
            profileAvatarDraft = partnerReceivedAvatarDraft
        } else {
            usingPartnerAvatarDraft = false
            profileAvatarDraft = partnerAvatarBeforeUse
        }
    }

    func cancelPartnerProfileEdit() {
        profileNameDraft = state.partnerNameOverride ?? state.partnerSentName ?? ""
        profileAvatarDraft = state.partnerAvatarOverride
        usingPartnerNameDraft = state.partnerNameOverride == nil && state.partnerSentName != nil
        usingPartnerAvatarDraft = state.partnerAvatarOverride == nil
    }

    func savePartnerProfile() {
        let name = usingPartnerNameDraft ? nil : profileNameDraft
        let avatar = usingPartnerAvatarDraft ? nil : profileAvatarDraft
        let previousAvatar = state.partnerAvatarOverride
        perform {
            try await self.client.setPartnerOverrides(name: name, avatar: avatar)
            if let avatar, !avatar.isEmpty, avatar != previousAvatar { try await self.client.recordRecentEmoji(avatar) }
        }
    }

    var skipProfileName: String {
        #if DEBUG
            if let testName = ProcessInfo.processInfo.environment["LITTLEHEARTS_TEST_NAME"],
                let normalized = MessageContent.normalizedName(testName)
            {
                return normalized
            }
        #endif
        return MessageContent.defaultName(
            buildSuffix: Bundle.main.object(forInfoDictionaryKey: "TrayBuildLabelSuffix") as? String ?? "",
            fullName: NSFullUserName(), userName: NSUserName())
    }

    func saveProfile(skip: Bool = false) {
        let name: String
        if skip {
            name = skipProfileName
        } else {
            guard let normalized = MessageContent.normalizedName(ownNameDraft) else { return }
            name = normalized
        }
        let avatar = skip ? nil : ownAvatarDraft
        let currentAvatar = state.ownAvatar
        perform {
            try await self.client.completeOwnProfile(name: name, avatar: avatar)
            if (avatar ?? "") != (currentAvatar ?? ""), let avatar, !avatar.isEmpty {
                try await self.client.recordRecentEmoji(avatar)
            }
        }
    }

    func setTheme(_ theme: AppTheme) { perform { try await self.client.setTheme(theme) } }
    func setAutoClear(_ hours: Int) { perform { try await self.client.setAutoClearHours(hours) } }

    func setStartsAtLogin(_ enabled: Bool) {
        guard AppStorageIdentity.supportsLoginItem else { return }
        let defaults = UserDefaults.standard
        defaults.set(enabled, forKey: Self.startAtLoginChoiceKey)
        let installed = Self.isInstalledCopy
        let status = SMAppService.mainApp.status
        do {
            if enabled {
                guard installed else {
                    defaults.removeObject(forKey: Self.lastRunVersionKey)
                    startsAtLogin = Self.loginServiceEnabled
                    actionError = "Move \(AppStorageIdentity.displayName) to Applications to start it at login."
                    return
                }
                guard status != .requiresApproval else {
                    startsAtLogin = true
                    actionError = nil
                    return
                }
                try SMAppService.mainApp.register()
            } else {
                try SMAppService.mainApp.unregister()
            }
            startsAtLogin = Self.loginServiceEnabled
            actionError = nil
        } catch {
            startsAtLogin = Self.loginServiceEnabled
            actionError = "Could not update Start at Login."
        }
    }

    /// Before a keep-pairing uninstall removes the login item: if it was on, let the reinstalled app's
    /// next version change register it again. An off choice stays off.
    func rememberStartAtLoginForReinstall() {
        guard AppStorageIdentity.supportsLoginItem,
            UserDefaults.standard.object(forKey: Self.startAtLoginChoiceKey) as? Bool == true
        else { return }
        UserDefaults.standard.removeObject(forKey: Self.lastRunVersionKey)
        UserDefaults.standard.synchronize()
    }

    func checkForUpdates() {
        guard AppStorageIdentity.isRelease else {
            updateMessage = "Developer builds do not check for updates."
            showReleaseLink = false
            return
        }
        guard !isCheckingForUpdates else { return }
        isCheckingForUpdates = true
        updateMessage = nil
        showReleaseLink = false
        Task { @MainActor in
            defer { isCheckingForUpdates = false }
            do {
                let url = URL(string: "https://api.github.com/repos/NeelAPatel/LittleHearts/releases/latest")!
                var request = URLRequest(url: url)
                request.httpMethod = "GET"
                request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
                let (data, response) = try await URLSession.shared.data(for: request)
                guard let response = response as? HTTPURLResponse, (200...299).contains(response.statusCode) else {
                    throw UpdateCheckError.badResponse
                }
                let release = try JSONDecoder().decode(LatestRelease.self, from: data)
                let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? ""
                guard let isNewer = ReleaseVersionComparison.isNewerRelease(tagName: release.tagName, than: version)
                else {
                    throw UpdateCheckError.badVersion
                }
                if isNewer {
                    updateMessage = "A newer version is available."
                    showReleaseLink = true
                } else {
                    updateMessage = "\(AppStorageIdentity.displayName) is up to date."
                }
            } catch {
                updateMessage = "Could not check for updates."
                showReleaseLink = true
            }
        }
    }

    func openLatestRelease() {
        guard let url = URL(string: "https://github.com/NeelAPatel/LittleHearts/releases/latest") else { return }
        NSWorkspace.shared.open(url)
    }

    private func configureInitialStartAtLogin() {
        guard AppStorageIdentity.supportsLoginItem else {
            startsAtLogin = false
            return
        }
        let defaults = UserDefaults.standard
        let status = SMAppService.mainApp.status
        if defaults.object(forKey: Self.startAtLoginChoiceKey) == nil, status == .enabled {
            // Preserve an enabled item from 1.0.3 as the user's choice.
            defaults.set(true, forKey: Self.startAtLoginChoiceKey)
        }
        // A fresh install starts at login by default. 1.0.3 set its setup key once it had done that,
        // so an item its user turned off stays off.
        if defaults.object(forKey: Self.startAtLoginChoiceKey) == nil,
            !defaults.bool(forKey: "startAtLoginSetup." + Self.profileSuffix), Self.isInstalledCopy
        {
            defaults.set(true, forKey: Self.startAtLoginChoiceKey)
            defaults.removeObject(forKey: Self.lastRunVersionKey)
        }
        let choice = defaults.object(forKey: Self.startAtLoginChoiceKey) as? Bool
        let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String
        let versionChanged = defaults.string(forKey: Self.lastRunVersionKey) != version
        let missing = status == .notRegistered || status == .notFound
        let installed = Self.isInstalledCopy
        if InstallGuard.shouldRegister(
            choice: choice, versionChanged: versionChanged, missing: missing, installed: installed)
        {
            try? SMAppService.mainApp.register()
        } else if choice == true && missing && !installed {
            // Retry if the user later moves this Developer copy into Applications.
            defaults.removeObject(forKey: Self.lastRunVersionKey)
        }
        if let version, !(choice == true && missing && !installed) {
            defaults.set(version, forKey: Self.lastRunVersionKey)
        }
        startsAtLogin = Self.loginServiceEnabled
    }

    func exportLog() {
        let panel = NSSavePanel()
        panel.nameFieldStringValue = "\(AppStorageIdentity.displayName) Send Log.txt"
        panel.allowedContentTypes = [.plainText]
        guard panel.runModal() == .OK, let url = panel.url else { return }
        Task {
            do {
                let data = try await client.exportLog()
                try data.write(to: url, options: .atomic)
            } catch { actionError = "Could not save the send log." }
        }
    }

    func unlink() {
        clearPairingDrafts()
        perform { try await self.client.unlink() }
    }

    var canContinueAboutYou: Bool { MessageContent.normalizedName(ownNameDraft) != nil }
    var canSaveYourProfile: Bool { MessageContent.normalizedName(ownProfileNameDraft) != nil }

    private func clearPairingDrafts() {
        codeInput = ""
        draft = ""
        ownNameDraft = ""
        ownAvatarDraft = nil
        ownProfileNameDraft = ""
        ownProfileAvatarDraft = nil
        profileNameDraft = ""
        profileAvatarDraft = nil
        usingPartnerNameDraft = false
        usingPartnerAvatarDraft = false
        partnerNameBeforeUse = nil
        partnerAvatarBeforeUse = nil
        partnerReceivedNameDraft = nil
        partnerReceivedAvatarDraft = nil
        isConfirmingPair = false
    }

    func requestUninstall(keepPairing: Bool) { onUninstall?(keepPairing) }

    private func perform(_ operation: @escaping @MainActor () async throws -> Void) {
        actionError = nil
        Task { @MainActor in
            do { try await operation() } catch ClientCommandError.notConnected {
                self.screen = .firstRun
                self.actionError = "The server is offline. Try again when it reconnects."
            } catch ClientCommandError.invalidCode { self.screen = .codeNotValid } catch ClientCommandError.invalidText
            { self.actionError = "Messages can contain up to 150 characters." } catch {
                self.actionError = "Could not complete that action."
            }
            self.state = await self.client.state
        }
    }

    private static var loginServiceEnabled: Bool {
        let status = SMAppService.mainApp.status
        return status == .enabled || status == .requiresApproval
    }

    private static var isInstalledCopy: Bool {
        InstallGuard.installed(
            bundle: Bundle.main.bundleURL, home: FileManager.default.homeDirectoryForCurrentUser)
    }

    private struct LatestRelease: Decodable {
        let tagName: String
        private enum CodingKeys: String, CodingKey { case tagName = "tag_name" }
    }

    private enum UpdateCheckError: Error { case badResponse, badVersion }
}
