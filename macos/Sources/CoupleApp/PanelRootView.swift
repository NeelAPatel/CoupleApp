import LittleHeartsCore
import SwiftUI

struct PanelRootView: View {
    @ObservedObject var model: AppModel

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

            switch model.screen {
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
        .padding(16)
        .frame(width: 360)
        .fixedSize(horizontal: false, vertical: true)
        // Softens what shows through the popover, so text keeps its contrast.
        .background(Color(nsColor: .windowBackgroundColor).opacity(0.85))
        .preferredColorScheme(model.state.theme == .system ? nil : model.state.theme == .dark ? .dark : .light)
        .animation(.easeInOut(duration: 0.14), value: model.screen)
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
        Button(action: action) { Image(systemName: symbol) }
            .buttonStyle(.borderless)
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
        .buttonStyle(.plain)
        .help("Edit partner avatar")
        .accessibilityLabel("Edit partner avatar")
        .accessibilityIdentifier("editPartnerAvatar")
    }
}
