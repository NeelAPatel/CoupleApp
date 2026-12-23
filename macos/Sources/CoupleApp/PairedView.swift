import LittleHeartsCore
import SwiftUI

struct PairedView: View {
    @ObservedObject var model: AppModel
    @State private var showUnlinkConfirmation = false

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

            VStack(alignment: .leading, spacing: 6) {
                HStack {
                    Text(model.state.partnerName).font(.caption.weight(.medium)).foregroundStyle(.secondary)
                    Spacer()
                    if model.state.message != nil {
                        IconButton(symbol: "xmark", help: "Clear partner's message", label: "Clear partner's message", identifier: "clearPartnerMessage") {
                            model.clearPartnerMessage()
                        }
                    }
                }
                ScrollView(.vertical) {
                    Text(model.state.message?.text ?? "No message yet.")
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .foregroundStyle(model.state.message == nil ? .secondary : .primary)
                        .textSelection(.enabled)
                }
                .frame(maxHeight: model.state.message == nil ? 26 : 68)
                .padding(10)
                .background(.thinMaterial, in: RoundedRectangle(cornerRadius: 12))
                if let message = model.state.message {
                    Label(timeText(message.sentAt), systemImage: "clock")
                        .font(.caption2)
                        .foregroundStyle(.secondary)
                }
            }
            .accessibilityIdentifier("partnerMessageBubble")

            if let message = model.state.lastSentMessage {
                VStack(alignment: .trailing, spacing: 5) {
                    Text(message.text)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .textSelection(.enabled)
                    HStack(spacing: 5) {
                        Text(timeText(message.sentAt))
                        SendStatusView(status: model.state.lastSentStatus)
                    }
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                }
                .padding(10)
                .background(.thinMaterial, in: RoundedRectangle(cornerRadius: 12))
                .frame(maxWidth: .infinity, alignment: .trailing)
                .accessibilityElement(children: .combine)
                .accessibilityIdentifier("ourLastMessageBubble")
            }

            TextField("Write a little note…", text: $model.draft, axis: .vertical)
                .lineLimit(1...3)
                .textFieldStyle(.roundedBorder)
                .onChange(of: model.draft) { _, value in
                    if value.count > 150 { model.draft = String(value.prefix(150)) }
                }
                .onSubmit(model.sendDraft)
                .accessibilityLabel("Reply message")
                .accessibilityIdentifier("replyField")

            HStack(alignment: .center) {
                if model.draft.count >= 120 {
                    Text("\(model.draft.count) / 150")
                        .font(.caption.monospacedDigit())
                        .foregroundStyle(model.draft.count > 150 ? .red : .secondary)
                        .accessibilityIdentifier("replyCounter")
                }
                Spacer()
                Button(action: model.sendDraft) {
                    Label("Send", systemImage: "arrow.up")
                }
                .buttonStyle(.glassProminent)
                .keyboardShortcut(.defaultAction)
                .disabled(model.draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty || model.draft.count > 150)
                .accessibilityIdentifier("sendReply")
            }

            if let supportId = model.state.supportId {
                Text("Support ID: \(Client.formattedSupportId(supportId))")
                    .font(.caption2)
                    .foregroundStyle(.tertiary)
                    .textSelection(.enabled)
            }
        }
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
