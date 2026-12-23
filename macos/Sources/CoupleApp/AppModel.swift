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
    private static let menuBarKey = "menuBarIconOnly." + (ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
    @Published var draft = ""
    @Published var profileNameDraft = ""
    @Published var profileAvatarDraft = "🐻"
    @Published var customAvatarDraft = ""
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
            if snapshot.partnerNameComplete {
                screen = .paired
            } else {
                prepareProfileEdit()
                screen = .namePartner
            }
        } else if previous.isPaired && !snapshot.isPaired {
            screen = .firstRun
        } else if previous.pairingRole != nil && snapshot.pairingRole == nil && !snapshot.isPaired {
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
        screen = .waiting
        perform { try await self.client.confirmPairing() }
    }

    func cancelPairing() {
        perform { await self.client.cancelPairing(); self.screen = .firstRun }
    }

    func sendDraft() {
        guard !draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty, draft.count <= 150 else { return }
        let text = draft
        perform {
            try await self.client.send(text)
            self.draft = ""
        }
    }

    func clearPartnerMessage() { perform { try await self.client.clearMessage() } }

    func beginProfileEdit(from screen: PanelScreen) {
        profileReturnScreen = screen
        profileNameDraft = state.partnerName == "Partner" ? "" : state.partnerName
        profileAvatarDraft = state.avatar == "heart" ? "❤️" : state.avatar
        self.screen = .editPartner
    }

    private func prepareProfileEdit() {
        profileReturnScreen = .paired
        profileNameDraft = state.partnerName == "Partner" ? "" : state.partnerName
        profileAvatarDraft = state.avatar == "heart" ? "❤️" : state.avatar
    }

    func showEmojiPicker() {
        emojiReturnScreen = screen
        customAvatarDraft = ""
        screen = .emojiPicker
    }

    func cancelEmojiPicker() { screen = emojiReturnScreen }

    func chooseAvatar(_ emoji: String) {
        profileAvatarDraft = emoji
        let returnScreen = emojiReturnScreen
        screen = returnScreen
        if returnScreen == .paired || returnScreen == .settings {
            perform {
                try await self.client.setAvatar(emoji)
                try await self.client.recordRecentEmoji(emoji)
            }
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
            try await self.client.setAvatar(self.profileAvatarDraft)
            try await self.client.recordRecentEmoji(self.profileAvatarDraft)
            self.screen = destination
        }
    }

    func cancelProfileEdit() { screen = profileReturnScreen }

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
