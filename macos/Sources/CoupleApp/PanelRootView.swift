import LittleHeartsCore
import SwiftUI

struct PanelRootView: View {
    @ObservedObject var model: AppModel
    var onContentHeightChange: (CGFloat) -> Void = { _ in }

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

            FadingPanelScreen {
                screenView(model.screen)
            }
            .id(model.screen)
        }
        .padding(16)
        .frame(width: 360, alignment: .topLeading)
        .fixedSize(horizontal: false, vertical: true)
        .onGeometryChange(for: CGFloat.self) { proxy in
            proxy.size.height
        } action: { height in
            onContentHeightChange(height)
        }
        .frame(maxHeight: .infinity, alignment: .topLeading)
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
}

private struct FadingPanelScreen<Content: View>: View {
    @ViewBuilder var content: () -> Content
    @State private var opacity = 0.0

    var body: some View {
        content()
            .opacity(opacity)
            .onAppear {
                withAnimation(.easeOut(duration: 0.18)) { opacity = 1 }
            }
    }
}

/// Puts a scrolling view back where it was the last time it was on screen.
struct RememberScroll: ViewModifier {
    @Binding var offset: CGFloat
    @State private var position = ScrollPosition()
    @State private var isRestored = false

    func body(content: Content) -> some View {
        content
            .scrollPosition($position)
            .onScrollGeometryChange(for: CGFloat.self) { geometry in
                geometry.contentOffset.y + geometry.contentInsets.top
            } action: { _, y in
                if isRestored { offset = y }
            }
            .task {
                let saved = offset
                try? await Task.sleep(for: .milliseconds(60))
                position.scrollTo(y: saved)
                isRestored = true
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
    var size: CGFloat = 30
    let action: () -> Void

    var body: some View {
        Button(action: action) { Image(systemName: symbol).frame(width: size, height: size) }
            .buttonStyle(SoftButtonStyle())
            .foregroundStyle(.primary)
            .help(help)
            .accessibilityLabel(label)
            .accessibilityIdentifier(identifier)
    }
}

struct AvatarButton: View {
    let emoji: String?
    var size: CGFloat = 56
    var label: String = "Edit partner name"
    var identifier: String = "editPartner"
    let action: () -> Void

    var body: some View {
        Button(action: action) {
            Text(emoji == "heart" ? "❤️" : (emoji ?? ""))
                .font(.system(size: size * 0.5))
                .frame(width: size, height: size)
                .background(AppPalette.accent.opacity(0.2), in: Circle())
                .overlay(alignment: .bottomTrailing) {
                    Image(systemName: "pencil.circle.fill")
                        .symbolRenderingMode(.palette)
                        .foregroundStyle(.white, Color(nsColor: .systemGray))
                        .font(.system(size: size * 0.32))
                        .offset(x: 3, y: 3)
                }
        }
        .buttonStyle(SoftButtonStyle(shape: .circle))
        .help(label)
        .accessibilityLabel(label)
        .accessibilityIdentifier(identifier)
    }
}
