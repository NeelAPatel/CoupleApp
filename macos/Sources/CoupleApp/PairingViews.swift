import AppKit
import SwiftUI
import UniformTypeIdentifiers

struct FirstRunView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(alignment: .top) {
                ScreenHeading(title: "Little Hearts", subtitle: "A small note for someone you miss.")
            }
            HStack {
                Button("Enter code", action: model.enterCode)
                    .buttonStyle(.glass)
                    .disabled(model.state.cancelPending)
                    .accessibilityIdentifier("enterCode")
                Spacer()
                Button("Create code", action: model.createPairing)
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .disabled(model.state.cancelPending)
                    .accessibilityIdentifier("createCode")
            }
        }
    }
}

struct YourCodeView: View {
    @ObservedObject var model: AppModel
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var copied = false
    @State private var copyResetTask: Task<Void, Never>?
    @State private var refreshingCode = false
    @State private var refreshed = false
    @State private var refreshResetTask: Task<Void, Never>?
    @State private var refreshRotation = 0.0
    @State private var latestMessage: String?

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            ScreenHeading(title: "Your code", subtitle: "Share this one-time code with your partner.")
            Text(model.state.pairingCode ?? "···-···")
                .font(.system(size: 29, weight: .medium, design: .monospaced))
                .frame(maxWidth: .infinity)
                .padding(.vertical, 9)
                .accessibilityIdentifier("pairingCode")
            TimelineView(.periodic(from: .now, by: 1)) { _ in
                Label(expiryText, systemImage: "clock")
                    .font(.caption)
                    .foregroundStyle(.secondary)
            }
            HStack(spacing: 8) {
                Button {
                    guard let code = model.state.pairingCode else { return }
                    NSPasteboard.general.clearContents()
                    NSPasteboard.general.setString(code, forType: .string)
                    copyResetTask?.cancel()
                    withAnimation(.easeInOut(duration: 0.2)) { copied = true }
                    latestMessage = "Copied"
                    NSAccessibility.post(element: NSApp as Any, notification: .announcementRequested, userInfo: [.announcement: "Copied"])
                    copyResetTask = Task {
                        try? await Task.sleep(for: .seconds(1.5))
                        guard !Task.isCancelled else { return }
                        withAnimation(.easeInOut(duration: 0.2)) { copied = false }
                        if latestMessage == "Copied" { latestMessage = nil }
                    }
                } label: {
                    SwappingFluentIcon(icon: copied ? "checkmark" : "copy", showingCheckmark: copied, reduceMotion: reduceMotion)
                        .frame(width: 30, height: 30)
                }
                .buttonStyle(SoftButtonStyle())
                .foregroundStyle(.primary)
                .help(copied ? "Copied" : "Copy code")
                .accessibilityLabel(copied ? "Copied" : "Copy code")
                .accessibilityIdentifier("copyCode")
                .disabled(model.state.pairingCode == nil)
                .accessibilityValue(copied ? "Copied" : "")
                Button {
                    refreshingCode = true
                    model.refreshPairing()
                } label: {
                    FluentIcon(name: "arrow_clockwise")
                        .rotationEffect(.degrees(refreshRotation))
                        .frame(width: 30, height: 30)
                }
                .buttonStyle(SoftButtonStyle())
                .foregroundStyle(.primary)
                .help(refreshed ? "Code refreshed" : "Refresh code")
                .accessibilityLabel(refreshed ? "Code refreshed" : "Refresh code")
                .accessibilityIdentifier("refreshCode")
                .disabled(model.state.pairingCode == nil)
                Divider()
                    .frame(height: 18)
                HStack(spacing: 0) {
                    Button {} label: {
                        Image(systemName: "server.rack")
                            .frame(width: 30, height: 30)
                    }
                    .buttonStyle(SoftButtonStyle())
                    .foregroundStyle(.tertiary)
                    .accessibilityLabel("Server selection (disabled | coming soon)")
                    .accessibilityIdentifier("serverSelection")
                    .disabled(true)
                }
                .help("Server selection (disabled | coming soon)")
                if let latestMessage {
                    Text(latestMessage)
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .transition(.opacity)
                        .accessibilityHidden(true)
                }
                Spacer()
                Button("Cancel", action: model.cancelPairing)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("cancelPairing")
            }
        }
        .onChange(of: model.state.pairingCode) { oldCode, newCode in
            guard refreshingCode, let newCode, newCode != oldCode else { return }
            refreshingCode = false
            refreshResetTask?.cancel()
            withAnimation(.easeInOut(duration: 0.2)) { refreshed = true }
            latestMessage = "Code refreshed"
            NSAccessibility.post(element: NSApp as Any, notification: .announcementRequested, userInfo: [.announcement: "Code refreshed"])
            refreshResetTask = Task {
                try? await Task.sleep(for: .seconds(1.5))
                guard !Task.isCancelled else { return }
                withAnimation(.easeInOut(duration: 0.2)) { refreshed = false }
                if latestMessage == "Code refreshed" { latestMessage = nil }
            }
        }
        .onChange(of: model.actionError) { _, error in
            if refreshingCode, error != nil { refreshingCode = false }
        }
        .onChange(of: model.screen) { _, screen in
            if refreshingCode, screen != .yourCode { refreshingCode = false }
        }
        .task(id: refreshingCode) {
            guard refreshingCode, !reduceMotion else { return }
            while refreshingCode {
                withAnimation(.linear(duration: 0.8)) { refreshRotation += 360 }
                try? await Task.sleep(for: .milliseconds(800))
            }
        }
    }

    private var expiryText: String {
        guard let expiry = model.state.pairingExpiresAt else { return "Expires in 10 minutes" }
        let seconds = max(0, Int((expiry - Int64(Date().timeIntervalSince1970 * 1_000)) / 1_000))
        return "Expires in \(seconds / 60):\(String(format: "%02d", seconds % 60))"
    }
}

private struct FluentIcon: View {
    let name: String

    var body: some View {
        Group {
            if let url = Bundle.main.url(forResource: "ic_fluent_\(name)_16_regular", withExtension: "svg"),
               let image = NSImage(contentsOf: url) {
                Image(nsImage: image)
                    .renderingMode(.template)
                    .resizable()
                    .frame(width: 16, height: 16)
            }
        }
    }
}

private struct SwappingFluentIcon: View {
    let icon: String
    let showingCheckmark: Bool
    let reduceMotion: Bool

    var body: some View {
        ZStack {
            if showingCheckmark {
                FluentIcon(name: "checkmark")
                    .transition(reduceMotion ? .identity : .scale(scale: 0.5).combined(with: .opacity))
            } else {
                FluentIcon(name: icon)
                    .transition(reduceMotion ? .identity : .scale(scale: 0.5).combined(with: .opacity))
            }
        }
        .animation(reduceMotion ? nil : .easeInOut(duration: 0.2), value: showingCheckmark)
    }
}

struct EnterCodeView: View {
    @ObservedObject var model: AppModel
    @State private var cursor = 0
    @State private var codeFocused = false
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            ScreenHeading(title: "Enter code", subtitle: "Use the six-character code from your partner.")
            HStack(spacing: 8) {
                ForEach(0..<6, id: \.self) { index in
                    let characters = Array(model.codeInput)
                    let active = index == min(cursor, 5)
                    HStack(spacing: 1) {
                        if index < characters.count { Text(String(characters[index])) }
                        if active && codeFocused {
                            TimelineView(.periodic(from: .now, by: 0.5)) { context in
                                let visible = reduceMotion || Int(context.date.timeIntervalSinceReferenceDate * 2).isMultiple(of: 2)
                                Rectangle()
                                    .fill(AppPalette.accent)
                                    .frame(width: 1.5, height: 19)
                                    .opacity(visible ? 1 : 0)
                                    .accessibilityHidden(true)
                            }
                        }
                    }
                    .font(.system(size: 20, weight: .medium, design: .monospaced))
                    .frame(maxWidth: .infinity, minHeight: 46)
                    .background(.quaternary, in: RoundedRectangle(cornerRadius: 8))
                    .overlay {
                        if active && codeFocused {
                            RoundedRectangle(cornerRadius: 8).stroke(AppPalette.accent, lineWidth: 2)
                        }
                    }
                }
            }
            .accessibilityElement(children: .ignore)
            .accessibilityLabel("Six character pairing code")
            .accessibilityValue(model.codeInput)
            .accessibilityIdentifier("pairingCodeField")
            .background(CodeKeys(model: model, cursor: $cursor, isFocused: $codeFocused))
            HStack {
                Button("Back") { model.screen = .firstRun }
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("backFromCode")
                Spacer()
                Button("Connect", action: model.joinPairing)
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .disabled(model.codeInput.count != 6)
                    .accessibilityIdentifier("connectWithCode")
            }
        }
    }
}

/// The six cells act as one input; this takes their keys and paste.
private struct CodeKeys: NSViewRepresentable {
    let model: AppModel
    @Binding var cursor: Int
    @Binding var isFocused: Bool

    func makeNSView(context: Context) -> KeyView { KeyView() }

    func updateNSView(_ view: KeyView, context: Context) {
        view.onFocusChange = { isFocused = $0 }
        view.onKey = { event in
            var code = Array(model.codeInput)
            var position = min(cursor, code.count)
            switch event.keyCode {
            case 123: position = max(0, position - 1)
            case 124: position = min(code.count, position + 1)
            case 51:
                guard position > 0 else { return true }
                code.remove(at: position - 1)
                position -= 1
                model.updateCodeInput(String(code))
            default:
                guard !event.modifierFlags.contains(.command),
                      let typed = event.characters?.uppercased(), typed.count == 1,
                      "ABCDEFGHJKMNPQRSTUVWXYZ23456789".contains(typed), position < 6 else { return false }
                if position < code.count { code[position] = Character(typed) } else { code.append(Character(typed)) }
                position += 1
                model.updateCodeInput(String(code))
            }
            cursor = position
            return true
        }
        view.onPaste = { text in
            model.updateCodeInput(text)
            cursor = model.codeInput.count
        }
    }

    final class KeyView: NSView, PanelCodeInputResponder {
        var onKey: (NSEvent) -> Bool = { _ in false }
        var onPaste: (String) -> Void = { _ in }
        var onFocusChange: (Bool) -> Void = { _ in }
        override var acceptsFirstResponder: Bool { true }
        override func becomeFirstResponder() -> Bool {
            let accepted = super.becomeFirstResponder()
            if accepted { onFocusChange(true) }
            return accepted
        }
        override func resignFirstResponder() -> Bool {
            let accepted = super.resignFirstResponder()
            if accepted { onFocusChange(false) }
            return accepted
        }
        override func viewDidMoveToWindow() {
            DispatchQueue.main.async { [weak self] in
                if let self { self.window?.makeFirstResponder(self) }
            }
        }
        override func mouseDown(with event: NSEvent) { window?.makeFirstResponder(self) }
        override func keyDown(with event: NSEvent) { if !onKey(event) { super.keyDown(with: event) } }
        @objc func paste(_ sender: Any?) {
            if let text = NSPasteboard.general.string(forType: .string) { onPaste(text) }
        }
    }
}

struct ConfirmPairView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 13) {
            ScreenHeading(title: "Confirm pair", subtitle: "Ask your partner: do these emoji match?")
            Text(model.state.pairingEmojis.joined(separator: "  "))
                .font(.system(size: 32))
                .frame(maxWidth: .infinity)
                .padding(.vertical, 10)
                .accessibilityLabel("Pairing emoji \(model.state.pairingEmojis.joined(separator: " "))")
                .accessibilityIdentifier("pairingEmojiCheck")
            if model.isConfirmingPair {
                HStack(spacing: 8) {
                    ProgressView()
                    Text("Waiting for your partner…")
                        .font(.callout)
                        .foregroundStyle(.secondary)
                }
                .accessibilityIdentifier("confirmPairProgress")
            }
            HStack {
                Button("Start over", action: model.cancelPairing)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("startOverPairing")
                Spacer()
                Button("They don't match", action: model.cancelPairing)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("pairMismatch")
                Button("Confirm pair", action: model.confirmPairing)
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .disabled(model.isConfirmingPair)
                    .accessibilityIdentifier("confirmPair")
            }
        }
    }
}

struct WaitingView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            ScreenHeading(title: "Waiting", subtitle: waitingMessage)
            HStack(spacing: 10) {
                ProgressView()
                Text("Keep this window open while you pair.")
                    .font(.callout)
                    .foregroundStyle(.secondary)
            }
            HStack {
                Spacer()
                Button("Cancel", action: model.cancelPairing)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("cancelWaiting")
            }
        }
    }

    private var waitingMessage: String {
        if !model.state.pairingEmojis.isEmpty { return "Waiting for your partner to confirm the emoji." }
        if model.state.pairingRole == .creator { return "Waiting for your partner to enter your code." }
        return "Connecting with your partner…"
    }
}

struct CodeNotValidView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            ScreenHeading(title: "Code not valid", subtitle: "Ask your partner for a new code.")
            HStack {
                Button("Back", action: model.cancelPairing)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("backFromInvalidCode")
                Spacer()
                Button("Try another code", action: model.enterCode)
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .accessibilityIdentifier("tryAnotherCode")
            }
        }
    }
}

struct NamePartnerView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 13) {
            ScreenHeading(title: "About you", subtitle: "Your partner sees this right away, before your first message.")
            SystemEmojiAvatarButton(emoji: model.ownAvatarDraft ?? model.state.ownAvatar, size: 84,
                                    label: "Choose your avatar", identifier: "chooseOwnAvatar") { emoji in
                model.ownAvatarDraft = emoji
            }
            .frame(maxWidth: .infinity)
            TextField("Your name", text: $model.ownNameDraft)
                .textFieldStyle(.roundedBorder)
                .onChange(of: model.ownNameDraft) { _, value in
                    if value.count > 24 { model.ownNameDraft = String(value.prefix(24)) }
                }
                .accessibilityLabel("Your name")
                .accessibilityIdentifier("ownNameField")
            HStack {
                Text("Skip will use \(model.skipProfileName)")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .lineLimit(1)
                    .truncationMode(.tail)
                    .help("Skip will use \(model.skipProfileName)")
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .layoutPriority(-1)
                Button("Skip") { model.saveProfile(skip: true) }
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("skipAboutYou")
                Button("Continue") { model.saveProfile() }
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .accessibilityIdentifier("continueAboutYou")
            }
        }
    }
}
