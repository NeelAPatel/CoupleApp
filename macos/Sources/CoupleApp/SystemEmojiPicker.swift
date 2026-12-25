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
            DebugTrace.click(receiver.view)
            guard let inputView = receiver.view, let window = inputView.window else {
                DebugTrace.log(
                    "avatar.missing",
                    "viewMissing=\(receiver.view == nil) windowMissing=\(receiver.view?.window == nil)")
                return
            }
            NSApp.activate(ignoringOtherApps: true)
            DebugTrace.state("avatar.afterActivate", view: inputView)
            window.makeKey()
            DebugTrace.state("avatar.afterMakeKey", view: inputView)
            let becameFirstResponder = window.makeFirstResponder(inputView)
            DebugTrace.state("avatar.afterMakeFirstResponder", view: inputView, result: becameFirstResponder)
            inputView.inputContext?.activate()
            DebugTrace.state("avatar.afterInputContextActivate", view: inputView)
            NSApp.orderFrontCharacterPalette(nil)
            DebugTrace.state("avatar.afterPalette", view: inputView)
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

    override func becomeFirstResponder() -> Bool {
        let result = super.becomeFirstResponder()
        DebugTrace.state("receiver.becomeFirstResponder", view: self, result: result)
        return result
    }

    override func resignFirstResponder() -> Bool {
        let result = super.resignFirstResponder()
        DebugTrace.state("receiver.resignFirstResponder", view: self, result: result)
        return result
    }

    override func firstRect(forCharacterRange range: NSRange, actualRange: NSRangePointer?) -> NSRect {
        let rect = super.firstRect(forCharacterRange: range, actualRange: actualRange)
        DebugTrace.log("receiver.firstRect", "range=\(NSStringFromRange(range)) rect=\(NSStringFromRect(rect))")
        return rect
    }

    override func insertText(_ insertString: Any) {
        let value: String
        if let string = insertString as? String {
            value = string
        } else if let attributed = insertString as? NSAttributedString {
            value = attributed.string
        } else {
            DebugTrace.log("receiver.insertText", "length=0 isEmoji=false accepted=false")
            return
        }

        DebugTrace.log(
            "receiver.insertText",
            "length=\(value.count) isEmoji=\(value.unicodeScalars.contains { $0.properties.isEmoji }) accepted=\(value.count == 1 && value.unicodeScalars.contains { $0.properties.isEmoji })"
        )
        guard value.count == 1, value.unicodeScalars.contains(where: { $0.properties.isEmoji }) else { return }
        DebugTrace.acceptedPick(self)
        onPick(value)
        string = ""
        let resigned = window?.makeFirstResponder(nil)
        DebugTrace.state("receiver.afterAcceptedPick", view: self, result: resigned)
    }

    override func insertText(_ insertString: Any, replacementRange: NSRange) {
        insertText(insertString)
    }
}
