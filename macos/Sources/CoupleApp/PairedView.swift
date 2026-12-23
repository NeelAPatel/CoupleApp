import AppKit
import LittleHeartsCore
import SwiftUI

struct PairedView: View {
    @ObservedObject var model: AppModel
    @State private var showUnlinkConfirmation = false
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    private var receivedArrival: AnyTransition {
        reduceMotion ? .opacity : .move(edge: .leading).combined(with: .opacity)
    }

    private var sentArrival: AnyTransition {
        reduceMotion ? .opacity : .move(edge: .bottom).combined(with: .scale(scale: 0.9, anchor: .bottomTrailing)).combined(with: .opacity)
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(spacing: 12) {
                AvatarButton(emoji: model.state.avatar) { model.beginProfileEdit(from: .paired) }
                VStack(alignment: .leading, spacing: 4) {
                    Text(model.state.partnerName).font(.title3.weight(.semibold))
                    if model.state.serverOnline, let online = model.state.partnerOnline {
                        Label(online ? "Online" : "Away", systemImage: "circle.fill")
                            .font(.caption)
                            .foregroundStyle(online ? .green : .secondary)
                    }
                }
                Spacer()
                IconButton(symbol: "gearshape", help: "Settings", label: "Settings", identifier: "openSettings") {
                    model.screen = .settings
                }
            }

            // Theirs: avatar on the left. Ours: our icon on the right, inset from theirs.
            VStack(alignment: .leading, spacing: 3) {
                HStack(alignment: .bottom, spacing: rowSpacing) {
                    Text(model.state.avatar == "heart" ? "❤️" : model.state.avatar)
                        .font(.system(size: 17))
                        .frame(width: avatarSize, height: avatarSize)
                        .background(Color.primary.opacity(0.1), in: Circle())
                        .accessibilityLabel(model.state.partnerName)
                    CappedScroll {
                        Text(model.state.message?.text ?? "No message yet.")
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .foregroundStyle(model.state.message == nil ? .secondary : .primary)
                            .textSelection(.enabled)
                    }
                    .modifier(Bubble())
                    .id(model.state.message?.sentAt)
                    .transition(receivedArrival)
                }
                if let message = model.state.message {
                    HStack(spacing: 6) {
                        Image(systemName: "clock")
                            .accessibilityHidden(true)
                        Text(timeText(message.sentAt))
                        IconButton(symbol: "xmark", help: "Clear partner's message", label: "Clear partner's message", identifier: "clearPartnerMessage", size: 18) {
                            model.clearPartnerMessage()
                        }
                    }
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .padding(.leading, avatarSize + rowSpacing + 10)
                }
            }
            .padding(.trailing, avatarSize + rowSpacing)
            .accessibilityIdentifier("partnerMessageBubble")

            if let message = model.state.lastSentMessage {
                VStack(alignment: .trailing, spacing: 3) {
                    HStack(alignment: .bottom, spacing: rowSpacing) {
                        CappedScroll {
                            Text(message.text)
                                .frame(maxWidth: .infinity, alignment: .leading)
                                .textSelection(.enabled)
                        }
                        .modifier(Bubble())
                        .id(message.sentAt)
                        .transition(sentArrival)
                        Button { model.showEmojiPicker() } label: {
                            if let own = model.state.ownAvatar {
                                Text(own).font(.system(size: 17))
                                    .frame(width: avatarSize, height: avatarSize)
                                    .background(Color.primary.opacity(0.1), in: Circle())
                            } else {
                                Image(systemName: "person.crop.circle.fill")
                                    .resizable()
                                    .foregroundStyle(.secondary)
                                    .frame(width: avatarSize, height: avatarSize)
                            }
                        }
                        .buttonStyle(SoftButtonStyle(shape: .circle))
                        .help("Choose your avatar")
                        .accessibilityLabel("Choose your avatar")
                        .accessibilityIdentifier("ownAvatar")
                    }
                    HStack(spacing: 5) {
                        Text(timeText(message.sentAt))
                        SendStatusView(status: model.state.lastSentStatus)
                    }
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .padding(.trailing, avatarSize + rowSpacing + 10)
                }
                .frame(maxWidth: .infinity, alignment: .trailing)
                .padding(.leading, avatarSize + rowSpacing)
                .accessibilityElement(children: .contain)
                .accessibilityIdentifier("ourLastMessageBubble")
                .transition(.opacity)
            }

            HStack(alignment: .bottom, spacing: 8) {
                TextField("Write a little note…", text: $model.draft, axis: .vertical)
                    .lineLimit(1...3)
                    .textFieldStyle(.roundedBorder)
                    .onChange(of: model.draft) { _, value in
                        if value.count > 150 { model.draft = String(value.prefix(150)) }
                    }
                    .onKeyPress(phases: .down) { keyPress in
                        guard keyPress.key == .return else { return .ignored }
                        if keyPress.modifiers.contains(.shift) {
                            // The text system's own "new line in a field" action (Option+Return).
                            NSApp.sendAction(#selector(NSResponder.insertNewlineIgnoringFieldEditor(_:)), to: nil, from: nil)
                        } else {
                            model.sendDraft()
                        }
                        return .handled
                    }
                    .accessibilityLabel("Reply message")
                    .accessibilityIdentifier("replyField")
                Button(action: model.sendDraft) {
                    if reduceMotion {
                        Image(systemName: "arrow.up")
                    } else {
                        Image(systemName: "arrow.up")
                            .symbolEffect(.bounce, value: model.state.lastSentMessage?.sentAt)
                    }
                }
                    .buttonStyle(.glassProminent)
                    .buttonBorderShape(.circle)
                    .controlSize(.large)
                    .tint(AppPalette.accent)
                    .disabled(model.draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty || model.draft.count > 150)
                    .help("Send")
                    .accessibilityLabel("Send")
                    .accessibilityIdentifier("sendReply")
            }

            if model.draft.count >= 120 {
                Text("\(model.draft.count) / 150")
                    .font(.caption.monospacedDigit())
                    .foregroundStyle(.secondary)
                    .accessibilityIdentifier("replyCounter")
            }
        }
        .animation(reduceMotion ? .easeOut(duration: 0.14) : .spring(duration: 0.42, bounce: 0.3), value: model.state.message?.sentAt)
        .animation(reduceMotion ? .easeOut(duration: 0.14) : .spring(duration: 0.42, bounce: 0.3), value: model.state.lastSentMessage?.sentAt)
        .animation(reduceMotion ? .easeOut(duration: 0.12) : .easeInOut(duration: 0.25), value: model.state.lastSentStatus)
        .alert("Unlink partner?", isPresented: $showUnlinkConfirmation) {
            Button("Cancel", role: .cancel) { }
                .accessibilityIdentifier("cancelUnlink")
            Button("Unlink", role: .destructive) { model.unlink() }
                .accessibilityIdentifier("confirmUnlink")
        } message: {
            Text("This can't be undone. You'll need to pair again.")
        }
    }
}

private let avatarSize: CGFloat = 28
private let rowSpacing: CGFloat = 8

/// As tall as its text up to three lines, then it scrolls.
private struct CappedScroll<Content: View>: View {
    @ViewBuilder let content: Content
    @State private var height: CGFloat = 18

    var body: some View {
        ScrollView(.vertical) {
            content.onGeometryChange(for: CGFloat.self) { $0.size.height } action: { height = $0 }
        }
        .frame(height: min(height, 50))
    }
}

private struct Bubble: ViewModifier {
    func body(content: Content) -> some View {
        content
            .padding(.horizontal, 12)
            .padding(.vertical, 8)
            .background(Color.primary.opacity(0.1), in: RoundedRectangle(cornerRadius: 16))
    }
}

private struct SendStatusView: View {
    let status: SendStatus?

    var body: some View {
        Group {
            switch status {
            case .sending:
                ProgressView().controlSize(.mini).help("Sending")
            case .held:
                Label("Holding your message", systemImage: "exclamationmark.triangle")
                    .labelStyle(.titleAndIcon)
                    .foregroundStyle(.orange)
            case .sent:
                Label("Sent", systemImage: "checkmark")
            case .error:
                Label("Couldn't send", systemImage: "exclamationmark.circle")
                    .foregroundStyle(.red)
            case nil:
                EmptyView()
            }
        }
        .accessibilityIdentifier("lastMessageStatus")
    }
}

private func timeText(_ milliseconds: Int64) -> String {
    DateFormatter.localizedString(from: Date(timeIntervalSince1970: TimeInterval(milliseconds) / 1_000),
                                  dateStyle: .medium, timeStyle: .short)
}
