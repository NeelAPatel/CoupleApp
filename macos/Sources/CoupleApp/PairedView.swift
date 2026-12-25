import AppKit
import LittleHeartsCore
import SwiftUI

extension Notification.Name {
    static let focusReplyField = Notification.Name("focusReplyField")
}

struct PairedView: View {
    @ObservedObject var model: AppModel
    @State private var showUnlinkConfirmation = false
    @State private var hoveringPartnerMessage = false
    @FocusState private var clearButtonFocused: Bool
    @FocusState private var replyFocused: Bool
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    private var receivedArrival: AnyTransition {
        reduceMotion ? .opacity : .move(edge: .leading).combined(with: .opacity)
    }

    private var sentArrival: AnyTransition {
        reduceMotion
            ? .opacity
            : .move(edge: .bottom).combined(with: .scale(scale: 0.9, anchor: .bottomTrailing)).combined(with: .opacity)
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            header
                .padding(.horizontal, -16)
            PanelNotices(model: model)

            pairedContent
        }
        .animation(
            reduceMotion ? .easeOut(duration: 0.14) : .spring(duration: 0.42, bounce: 0.3),
            value: model.state.message?.sentAt
        )
        .animation(
            reduceMotion ? .easeOut(duration: 0.14) : .spring(duration: 0.42, bounce: 0.3),
            value: model.state.lastSentMessage?.sentAt
        )
        .animation(
            reduceMotion ? .easeOut(duration: 0.12) : .easeInOut(duration: 0.25), value: model.state.lastSentStatus
        )
        .onAppear { focusReply() }
        .onReceive(NotificationCenter.default.publisher(for: .focusReplyField)) { _ in focusReply() }
        .alert("Unlink partner?", isPresented: $showUnlinkConfirmation) {
            Button("Cancel", role: .cancel) {}
                .accessibilityIdentifier("cancelUnlink")
            Button("Unlink", role: .destructive) { model.unlink() }
                .accessibilityIdentifier("confirmUnlink")
        } message: {
            Text("This can't be undone. You'll need to pair again.")
        }
    }

    private func focusReply() {
        guard NSApp.keyWindow != nil else { return }
        replyFocused = true
        DispatchQueue.main.async {
            guard replyFocused, let editor = NSApp.keyWindow?.firstResponder as? NSTextView else { return }
            editor.setSelectedRange(NSRange(location: (editor.string as NSString).length, length: 0))
        }
    }

    private var header: some View {
        HStack(spacing: 10) {
            AvatarFace(emoji: model.state.avatar, size: 44, emojiSize: 30)
                .accessibilityLabel("\(model.state.partnerName)'s avatar")
            VStack(alignment: .leading, spacing: 2) {
                Text(model.state.partnerName).font(.title3.weight(.semibold))
                if model.state.serverOnline, let online = model.state.partnerOnline {
                    Label(online ? "Online" : "Away", systemImage: "circle.fill")
                        .font(.caption).foregroundStyle(online ? .green : .secondary)
                }
            }
            Spacer()
            Button {
                model.onOpenSettings?()
            } label: {
                Image(systemName: "gearshape")
            }
            .buttonStyle(.glass).buttonBorderShape(.circle).controlSize(.large)
            .help("Settings").accessibilityLabel("Settings").accessibilityIdentifier("openSettings")
        }
        .padding(.horizontal, 16)
        .padding(.vertical, 10)
        .frame(maxWidth: .infinity, alignment: .leading)
        // The fill also covers the safe area above, which is the popover's arrow.
        .background(.quinary)
        .overlay(alignment: .bottom) { Divider() }
    }

    private var pairedContent: some View {
        VStack(alignment: .leading, spacing: 12) {
            // Theirs: avatar on the left. Ours: our icon on the right, inset from theirs.
            VStack(alignment: .leading, spacing: 3) {
                HStack(alignment: .bottom, spacing: rowSpacing) {
                    AvatarFace(emoji: model.state.avatar, size: avatarSize, emojiSize: 17)
                        .frame(width: avatarSize, height: avatarSize)
                        .accessibilityLabel(model.state.partnerName)
                    CappedScroll {
                        Text(model.state.message?.text ?? "No message yet")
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
                        MessageTime(sentAt: message.sentAt)
                        IconButton(
                            symbol: "xmark", help: "Clear partner's message", label: "Clear partner's message",
                            identifier: "clearPartnerMessage", size: 18
                        ) {
                            model.clearPartnerMessage()
                        }
                        .focused($clearButtonFocused)
                        .opacity(hoveringPartnerMessage || clearButtonFocused ? 1 : 0)
                        .accessibilityHidden(false)
                        .animation(.easeInOut(duration: 0.14), value: hoveringPartnerMessage || clearButtonFocused)
                    }
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .padding(.leading, avatarSize + rowSpacing + 10)
                }
            }
            .onHover { hoveringPartnerMessage = $0 }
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
                        AvatarFace(emoji: model.state.ownAvatar, size: avatarSize, emojiSize: 17)
                            .frame(width: avatarSize, height: avatarSize)
                            .accessibilityLabel("Your avatar")
                            .accessibilityIdentifier("ownAvatar")
                    }
                    HStack(spacing: 5) {
                        MessageTime(sentAt: message.sentAt)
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
                    .focused($replyFocused)
                    .lineLimit(1...3)
                    .textFieldStyle(.roundedBorder)
                    .onChange(of: model.draft) { _, value in
                        if value.count > 150 { model.draft = String(value.prefix(150)) }
                    }
                    .onKeyPress(phases: .down) { keyPress in
                        guard keyPress.key == .return else { return .ignored }
                        if keyPress.modifiers.contains(.shift) {
                            // The text system's own "new line in a field" action (Option+Return).
                            NSApp.sendAction(
                                #selector(NSResponder.insertNewlineIgnoringFieldEditor(_:)), to: nil, from: nil)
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
                .disabled(
                    model.draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty || model.draft.count > 150
                )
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
            content.onGeometryChange(for: CGFloat.self) {
                $0.size.height
            } action: {
                height = $0
            }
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
                Image(systemName: "checkmark")
                    .help("Sent")
                    .accessibilityLabel("Sent")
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

private struct MessageTime: View {
    let sentAt: Int64

    var body: some View {
        TimelineView(.everyMinute) { context in
            Text(formattedTime(at: context.date))
        }
    }

    private func formattedTime(at now: Date) -> String {
        let sent = Date(timeIntervalSince1970: TimeInterval(sentAt) / 1_000)
        let calendar = Calendar.current
        if calendar.isDate(sent, inSameDayAs: now) {
            return DateFormatter.localizedString(from: sent, dateStyle: .none, timeStyle: .short)
        }
        if calendar.isDateInYesterday(sent) {
            let formatter = DateFormatter()
            formatter.doesRelativeDateFormatting = true
            formatter.dateStyle = .medium
            formatter.timeStyle = .none
            return formatter.string(from: sent)
        }
        let formatter = DateFormatter()
        formatter.setLocalizedDateFormatFromTemplate("MMMd")
        return formatter.string(from: sent)
    }
}
