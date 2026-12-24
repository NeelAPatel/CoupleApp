import AppKit
import SwiftUI

struct SystemEmojiAvatarButton: View {
    let emoji: String?
    let size: CGFloat
    let label: String
    let identifier: String
    let onPick: (String) -> Void

    @State private var receiver = EmojiReceiverReference()

    var body: some View {
        AvatarButton(emoji: emoji, size: size, label: label, identifier: identifier) {
            guard let inputView = receiver.view, let window = inputView.window else { return }
            NSApp.activate(ignoringOtherApps: true)
            window.makeKey()
            window.makeFirstResponder(inputView)
            inputView.inputContext?.activate()
            NSApp.orderFrontCharacterPalette(nil)
        }
        // Behind the button, so the hidden text view can never swallow clicks on the circle.
        .background {
            EmojiInputReceiver(receiver: receiver, onPick: onPick)
                .frame(width: 1, height: 1)
                .clipped()
                .opacity(0.01)
                .allowsHitTesting(false)
                .accessibilityHidden(true)
        }
    }
}

private final class EmojiReceiverReference {
    weak var view: EmojiInputTextView?
}

private struct EmojiInputReceiver: NSViewRepresentable {
    let receiver: EmojiReceiverReference
    let onPick: (String) -> Void

    func makeNSView(context: Context) -> EmojiInputTextView {
        let view = EmojiInputTextView(frame: .zero)
        view.isEditable = true
        view.isSelectable = true
        view.isRichText = false
        view.drawsBackground = false
        view.textContainerInset = .zero
        view.onPick = onPick
        receiver.view = view
        return view
    }

    func updateNSView(_ nsView: EmojiInputTextView, context: Context) {
        nsView.onPick = onPick
        receiver.view = nsView
    }
}

@MainActor
private final class EmojiInputTextView: NSTextView {
    var onPick: (String) -> Void = { _ in }

    override var acceptsFirstResponder: Bool { true }

    override func insertText(_ insertString: Any) {
        let value: String
        if let string = insertString as? String { value = string }
        else if let attributed = insertString as? NSAttributedString { value = attributed.string }
        else { return }

        guard value.count == 1, value.unicodeScalars.contains(where: { $0.properties.isEmoji }) else { return }
        onPick(value)
        string = ""
        window?.makeFirstResponder(nil)
    }

    override func insertText(_ insertString: Any, replacementRange: NSRange) {
        insertText(insertString)
    }
}
