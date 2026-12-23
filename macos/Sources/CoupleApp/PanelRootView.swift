import LittleHeartsCore
import SwiftUI

struct PanelRootView: View {
    @ObservedObject var model: AppModel
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    private var screenTransition: AnyTransition {
        if reduceMotion { return .opacity }
        let slidesFromRight = isForward(from: model.previousScreen, to: model.screen)
        return .asymmetric(
            insertion: .move(edge: slidesFromRight ? .trailing : .leading).combined(with: .opacity),
            removal: .opacity
        )
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            if model.state.connection == .updateNeeded {
                NoticeBanner(title: "Update needed", detail: "Update Little Hearts to connect.", symbol: "exclamationmark.triangle")
            } else if !model.state.serverOnline {
                NoticeBanner(title: "Server offline", detail: "Pairing and messages resume when it reconnects.", symbol: "wifi.slash")
            }
            if let error = model.actionError {
                Label(error, systemImage: "exclamationmark.circle")
                    .font(.callout)
                    .foregroundStyle(.red)
                    .accessibilityIdentifier("actionError")
            } else if let error = model.state.error, error != "Code not valid", error != "Update needed" {
                Label(error, systemImage: "exclamationmark.circle")
                    .font(.callout)
                    .foregroundStyle(.red)
                    .accessibilityIdentifier("clientError")
            }

            ZStack(alignment: .topLeading) {
                screenView(model.screen)
                    .id(model.screen)
                    .transition(screenTransition)
            }
            .frame(maxWidth: .infinity, alignment: .topLeading)
            .fixedSize(horizontal: false, vertical: true)
            .clipped()
        }
        .padding(16)
        .frame(width: 360)
        .fixedSize(horizontal: false, vertical: true)
        .background {
            switch model.panelBackground {
            case .translucent: Rectangle().fill(.ultraThinMaterial)
            case .balanced: Rectangle().fill(Color(nsColor: .windowBackgroundColor).opacity(0.85))
            case .solid: Rectangle().fill(Color(nsColor: .windowBackgroundColor))
            }
        }
        .preferredColorScheme(model.state.theme == .system ? nil : model.state.theme == .dark ? .dark : .light)
        .animation(reduceMotion ? .easeInOut(duration: 0.14) : .easeInOut(duration: 0.22), value: model.screen)
        .clipShape(Rectangle())
    }

    @ViewBuilder
    private func screenView(_ screen: PanelScreen) -> some View {
        switch screen {
        case .firstRun: FirstRunView(model: model)
        case .yourCode: YourCodeView(model: model)
        case .enterCode: EnterCodeView(model: model)
        case .confirmPair: ConfirmPairView(model: model)
        case .waiting: WaitingView(model: model)
        case .codeNotValid: CodeNotValidView(model: model)
        case .namePartner: NamePartnerView(model: model, firstRun: true)
        case .paired: PairedView(model: model)
        case .editPartner: NamePartnerView(model: model, firstRun: false)
        case .emojiPicker: EmojiPickerView(model: model)
        case .settings: SettingsView(model: model)
        }
    }

    private func isForward(from oldScreen: PanelScreen, to newScreen: PanelScreen) -> Bool {
        if newScreen == .paired { return oldScreen == .namePartner || oldScreen == .confirmPair || oldScreen == .waiting }
        if newScreen == .firstRun { return false }
        let oldDepth = depth(of: oldScreen)
        let newDepth = depth(of: newScreen)
        if oldDepth != newDepth { return newDepth > oldDepth }
        if newScreen == .settings { return oldScreen == .paired || oldScreen == .firstRun }
        return true
    }

    private func depth(of screen: PanelScreen) -> Int {
        switch screen {
        case .firstRun: 0
        case .editPartner, .emojiPicker, .namePartner: 2
        case .yourCode, .enterCode, .confirmPair, .waiting, .codeNotValid, .paired, .settings: 1
        }
    }
}

struct NoticeBanner: View {
    let title: String
    let detail: String
    let symbol: String

    var body: some View {
        Label {
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.callout.weight(.semibold))
                Text(detail).font(.caption).foregroundStyle(.secondary)
            }
        } icon: {
            Image(systemName: symbol).foregroundStyle(.orange)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(10)
        .background(.quaternary, in: RoundedRectangle(cornerRadius: 10))
        .accessibilityElement(children: .combine)
        .accessibilityIdentifier("serverNotice")
    }
}

struct ScreenHeading: View {
    let title: String
    var subtitle: String? = nil

    var body: some View {
        VStack(alignment: .leading, spacing: 3) {
            Text(title).font(.title3.weight(.semibold))
            if let subtitle { Text(subtitle).font(.callout).foregroundStyle(.secondary) }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

struct IconButton: View {
    let symbol: String
    let help: String
    let label: String
    let identifier: String
    let action: () -> Void

    var body: some View {
        Button(action: action) { Image(systemName: symbol).frame(width: 30, height: 30) }
            .buttonStyle(SoftButtonStyle())
            .foregroundStyle(.primary)
            .help(help)
            .accessibilityLabel(label)
            .accessibilityIdentifier(identifier)
    }
}

struct AvatarButton: View {
    let emoji: String
    let action: () -> Void

    var body: some View {
        Button(action: action) {
            Text(emoji == "heart" ? "❤️" : emoji)
                .font(.system(size: 28))
                .frame(width: 56, height: 56)
                .background(AppPalette.accent.opacity(0.2), in: Circle())
                .overlay(alignment: .bottomTrailing) {
                    Image(systemName: "pencil.circle.fill")
                        .symbolRenderingMode(.palette)
                        .foregroundStyle(.white, Color(nsColor: .systemGray))
                        .font(.system(size: 18))
                        .offset(x: 3, y: 3)
                }
        }
        .buttonStyle(SoftButtonStyle(shape: .circle))
        .help("Edit partner name")
        .accessibilityLabel("Edit partner name")
        .accessibilityIdentifier("editPartner")
    }
}
