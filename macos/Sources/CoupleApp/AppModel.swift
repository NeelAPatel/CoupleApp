import AppKit
import Combine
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
    @Published var showInDock = UserDefaults.standard.bool(forKey: AppModel.showInDockKey) {
        didSet { UserDefaults.standard.set(showInDock, forKey: Self.showInDockKey) }
    }
    private static let menuBarKey = "menuBarIconOnly." + (ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
    private static let showInDockKey = "showInDock." + (ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
    @Published var draft = ""
    @Published private(set) var isConfirmingPair = false
    @Published var profileNameDraft = ""
    @Published var customAvatarDraft = ""
    @Published var selectedAvatarDraft: String?
    @Published var avatarCategory = "All"
    var settingsScrollOffset: CGFloat = 0
    var avatarScrollOffset: CGFloat = 0
    @Published var actionError: String?
    @Published private(set) var startsAtLogin = AppModel.loginServiceEnabled

    let client: Client
    private var isStarted = false
    private var profileReturnScreen: PanelScreen = .paired
    private var emojiReturnScreen: PanelScreen = .paired

    init(client: Client) { self.client = client }

    func start() {
        guard !isStarted else { return }
        isStarted = true
        Task {
            await client.start()
            let updates = await client.updates()
            for await snapshot in updates { receive(snapshot) }
        }
    }

    func receive(_ snapshot: CoupleUIState) {
        let previous = state
        state = snapshot
        if snapshot.error == "Code not valid" {
            screen = .codeNotValid
        } else if !previous.isPaired && snapshot.isPaired {
            isConfirmingPair = false
            if snapshot.partnerNameComplete {
                screen = .paired
            } else {
                prepareProfileEdit()
                screen = .namePartner
            }
        } else if previous.isPaired && !snapshot.isPaired {
            isConfirmingPair = false
            screen = .firstRun
        } else if previous.pairingRole != nil && snapshot.pairingRole == nil && !snapshot.isPaired {
            isConfirmingPair = false
            screen = .firstRun
        } else if let role = snapshot.pairingRole {
            if !snapshot.pairingEmojis.isEmpty { screen = .confirmPair }
            else if role == .creator { screen = snapshot.pairingCode == nil ? .waiting : .yourCode }
            else if screen != .enterCode { screen = .waiting }
        }
    }

    func createPairing() {
        actionError = nil
        screen = .waiting
        perform { try await self.client.createPairing() }
    }

    func enterCode() {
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
            do { try await self.client.joinPairing(code: self.codeInput) }
            catch ClientCommandError.invalidCode { self.screen = .codeNotValid }
        }
    }

    func confirmPairing() {
        isConfirmingPair = true
        perform {
            do { try await self.client.confirmPairing() }
            catch {
                self.isConfirmingPair = false
                throw error
            }
        }
    }

    func cancelPairing() {
        isConfirmingPair = false
        perform { await self.client.cancelPairing(); self.screen = .firstRun }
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

    func beginProfileEdit(from screen: PanelScreen) {
        profileReturnScreen = screen
        profileNameDraft = state.partnerName == "Partner" ? "" : state.partnerName
        self.screen = .editPartner
    }

    private func prepareProfileEdit() {
        profileReturnScreen = .paired
        profileNameDraft = state.partnerName == "Partner" ? "" : state.partnerName
    }

    func showEmojiPicker() {
        emojiReturnScreen = screen
        customAvatarDraft = ""
        selectedAvatarDraft = state.ownAvatar
        actionError = nil
        screen = .emojiPicker
    }

    func cancelEmojiPicker() {
        selectedAvatarDraft = nil
        customAvatarDraft = ""
        screen = emojiReturnScreen
    }

    /// Selects a proposed avatar; saving is a separate action.
    func chooseAvatar(_ emoji: String) {
        selectedAvatarDraft = emoji
        customAvatarDraft = emoji
        actionError = nil
    }

    /// Applies our own avatar; the partner's comes from their messages.
    func saveSelectedAvatar() {
        guard let emoji = selectedAvatarDraft, emoji != state.ownAvatar else { return }
        let destination = emojiReturnScreen
        selectedAvatarDraft = nil
        screen = destination
        perform {
            try await self.client.setOwnAvatar(emoji)
            try await self.client.recordRecentEmoji(emoji)
        }
    }

    func chooseCustomAvatar() {
        let candidate = customAvatarDraft.trimmingCharacters(in: .whitespacesAndNewlines)
        guard candidate.count == 1, candidate.unicodeScalars.contains(where: { $0.properties.isEmoji }) else {
            actionError = "Choose a single emoji."
            return
        }
        chooseAvatar(candidate)
    }

    func saveProfile(skip: Bool = false) {
        let destination = profileReturnScreen
        perform {
            try await self.client.setPartnerName(skip ? "Partner" : self.profileNameDraft, complete: true)
            self.screen = destination
        }
    }

    func cancelProfileEdit() { screen = profileReturnScreen }

    func returnToMainAfterPanelClose() {
        guard screen == .settings || screen == .editPartner || screen == .emojiPicker else { return }
        screen = state.isPaired ? .paired : .firstRun
    }

    func setTheme(_ theme: AppTheme) { perform { try await self.client.setTheme(theme) } }
    func setAutoClear(_ hours: Int) { perform { try await self.client.setAutoClearHours(hours) } }

    func setStartsAtLogin(_ enabled: Bool) {
        do {
            if enabled { try SMAppService.mainApp.register() }
            else { try SMAppService.mainApp.unregister() }
            startsAtLogin = Self.loginServiceEnabled
            actionError = nil
        } catch {
            startsAtLogin = Self.loginServiceEnabled
            actionError = "Could not update Start at Login."
        }
    }

    func exportLog() {
        let panel = NSSavePanel()
        panel.nameFieldStringValue = "Little Hearts Send Log.txt"
        panel.allowedContentTypes = [.plainText]
        guard panel.runModal() == .OK, let url = panel.url else { return }
        Task {
            do {
                let data = try await client.exportLog()
                try data.write(to: url, options: .atomic)
            }
            catch { actionError = "Could not save the send log." }
        }
    }

    func unlink() { perform { try await self.client.unlink() } }

    private func perform(_ operation: @escaping @MainActor () async throws -> Void) {
        actionError = nil
        Task { @MainActor in
            do { try await operation() }
            catch ClientCommandError.notConnected {
                self.screen = .firstRun
                self.actionError = "The server is offline. Try again when it reconnects."
            }
            catch ClientCommandError.invalidCode { self.screen = .codeNotValid }
            catch ClientCommandError.invalidText { self.actionError = "Messages can contain up to 150 characters." }
            catch { self.actionError = "Could not complete that action." }
            self.state = await self.client.state
        }
    }

    private static var loginServiceEnabled: Bool {
        let status = SMAppService.mainApp.status
        return status == .enabled || status == .requiresApproval
    }
}
