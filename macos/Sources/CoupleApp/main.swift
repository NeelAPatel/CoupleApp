import AppKit
import LittleHeartsCore

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private var panelController: LittleHeartsPanelController!
    private var client: Client!

    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            client = try Client.persistent(configuration: ClientConfiguration())
        } catch {
            fatalError("Little Hearts could not start its local storage.")
        }

        installEditMenu()
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.target = self
            button.action = #selector(togglePopover(_:))
            button.toolTip = "Little Hearts"
        }

        panelController = LittleHeartsPanelController(client: client)
        popover.contentViewController = panelController
        popover.behavior = .transient
        popover.contentSize = NSSize(width: 350, height: 500)
        updateStatusItem(CoupleUIState())

        Task {
            await client.start()
            let updates = await client.updates()
            for await state in updates {
                updateStatusItem(state)
                panelController.apply(state: state)
            }
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        Task { await client.stop() }
    }

    @objc private func togglePopover(_ sender: Any?) {
        guard let button = statusItem.button else { return }
        if popover.isShown {
            popover.performClose(sender)
        } else {
            popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
            NSApp.activate(ignoringOtherApps: true)
        }
    }

    private func updateStatusItem(_ state: CoupleUIState) {
        guard let button = statusItem.button else { return }
        let avatar = state.avatar == "heart" ? "♡" : state.avatar
        button.image = avatarImage(avatar, size: 20)
        button.imagePosition = .imageLeading
        let message = state.message?.text ?? "Little Hearts"
        let shortMessage = message.count > 30 ? String(message.prefix(30)) + "…" : message
        button.title = "  \(shortMessage)"
        button.setAccessibilityLabel("Little Hearts: \(message)")
    }

    private func installEditMenu() {
        let mainMenu = NSMenu()
        let editItem = NSMenuItem()
        editItem.title = "Edit"
        let editMenu = NSMenu(title: "Edit")
        editMenu.addItem(NSMenuItem(title: "Cut", action: #selector(NSText.cut(_:)), keyEquivalent: "x"))
        editMenu.addItem(NSMenuItem(title: "Copy", action: #selector(NSText.copy(_:)), keyEquivalent: "c"))
        editMenu.addItem(NSMenuItem(title: "Paste", action: #selector(NSText.paste(_:)), keyEquivalent: "v"))
        editMenu.addItem(.separator())
        editMenu.addItem(NSMenuItem(title: "Select All", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a"))
        for item in editMenu.items { item.keyEquivalentModifierMask = .command }
        editItem.submenu = editMenu
        mainMenu.addItem(editItem)
        NSApp.mainMenu = mainMenu
    }
}

@MainActor
private enum AppBootstrap {
    static var delegate: AppDelegate?
}

/// Keeps scroll content pinned to the top.
final class TopAlignedView: NSView {
    override var isFlipped: Bool { true }
}

@MainActor
final class LittleHeartsPanelController: NSViewController, NSTextFieldDelegate, NSTextViewDelegate {
    private let client: Client
    private var state = CoupleUIState()
    private var messageDraft = ""
    private var codeDraft = ""
    private var actionError: String?
    private var codeField: NSTextField?
    private var messageEditor: NSTextView?
    private var counterField: NSTextField?
    private var sendButton: NSButton?
    private var unlinkConfirmation = false
    private var isEnteringCode = false
    private var heightConstraint: NSLayoutConstraint?

    init(client: Client) {
        self.client = client
        super.init(nibName: nil, bundle: nil)
    }

    required init?(coder: NSCoder) { fatalError("init(coder:) is not supported") }

    override func loadView() {
        let scroll = NSScrollView()
        scroll.drawsBackground = false
        scroll.hasVerticalScroller = true
        scroll.borderType = .noBorder

        let content = TopAlignedView()
        let stack = NSStackView()
        stack.orientation = .vertical
        stack.alignment = .leading
        stack.distribution = .fill
        stack.spacing = 10
        stack.translatesAutoresizingMaskIntoConstraints = false
        content.addSubview(stack)
        content.translatesAutoresizingMaskIntoConstraints = false
        // The width constraint needs a common ancestor, so attach the document view before activating.
        scroll.documentView = content
        NSLayoutConstraint.activate([
            stack.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 16),
            stack.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -16),
            stack.topAnchor.constraint(equalTo: content.topAnchor, constant: 16),
            stack.bottomAnchor.constraint(equalTo: content.bottomAnchor, constant: -16),
            content.widthAnchor.constraint(equalTo: scroll.contentView.widthAnchor),
            content.leadingAnchor.constraint(equalTo: scroll.contentView.leadingAnchor),
            content.topAnchor.constraint(equalTo: scroll.contentView.topAnchor)
        ])
        view = scroll
        // A scroll view has no size of its own, so without these the popover opens empty.
        scroll.widthAnchor.constraint(equalToConstant: 350).isActive = true
        render(into: stack)
    }

    func apply(state newState: CoupleUIState) {
        if state.isPaired && !newState.isPaired {
            unlinkConfirmation = false
            isEnteringCode = false
            codeDraft = ""
        }
        state = newState
        guard isViewLoaded, let scroll = view as? NSScrollView, let content = scroll.documentView,
              let stack = content.subviews.first(where: { $0 is NSStackView }) as? NSStackView else { return }
        render(into: stack)
    }

    func controlTextDidChange(_ notification: Notification) {
        guard let field = notification.object as? NSTextField, field === codeField else { return }
        codeDraft = field.stringValue
    }

    func textDidChange(_ notification: Notification) {
        guard let editor = notification.object as? NSTextView, editor === messageEditor else { return }
        messageDraft = editor.string
        updateCounterAndSendState()
    }

    private func render(into stack: NSStackView) {
        if let field = codeField { codeDraft = field.stringValue }
        if let editor = messageEditor { messageDraft = editor.string }
        let typingSelection = messageEditor.flatMap { $0.window?.firstResponder === $0 ? $0.selectedRange() : nil }
        defer {
            if let typingSelection, let editor = messageEditor {
                editor.window?.makeFirstResponder(editor)
                editor.setSelectedRange(typingSelection)
            }
        }
        codeField = nil
        messageEditor = nil
        counterField = nil
        sendButton = nil
        stack.setViews([], in: .top)
        defer { fitHeight(to: stack) }

        let title = NSTextField(labelWithString: "Little Hearts")
        title.font = .systemFont(ofSize: 16, weight: .semibold)
        add(title, to: stack)

        let status = NSTextField(labelWithString: statusText)
        status.textColor = statusColor
        status.font = .systemFont(ofSize: 12)
        add(status, to: stack)

        if let error = actionError ?? state.error {
            let errorLabel = NSTextField(wrappingLabelWithString: error)
            errorLabel.textColor = .systemRed
            errorLabel.font = .systemFont(ofSize: 12)
            add(errorLabel, to: stack)
        }

        if state.pairingRole != nil {
            renderPairing(into: stack)
        } else if state.isPaired {
            renderPaired(into: stack)
        } else {
            renderUnpaired(into: stack)
        }

        let spacer = NSView()
        spacer.heightAnchor.constraint(equalToConstant: 4).isActive = true
        add(spacer, to: stack)
        add(button("Send log", style: .regular) { [weak self] in self?.sendLog() }, to: stack)
        add(button("Quit", style: .regular) { [weak self] in NSApp.terminate(self) }, to: stack)
    }

    private func sendLog() {
        let panel = NSSavePanel()
        panel.nameFieldStringValue = "little-hearts.log"
        panel.canCreateDirectories = true
        guard panel.runModal() == .OK, let url = panel.url else { return }
        Task { [weak self] in
            do {
                let data = try await self?.client.exportLog() ?? Data()
                try data.write(to: url, options: .atomic)
                NSWorkspace.shared.activateFileViewerSelecting([url])
            } catch {
                self?.actionError = "Could not save log"
                self?.refresh()
            }
        }
    }

    private var statusText: String {
        switch state.connection {
        case .connecting: return "Connecting to server…"
        case .offline: return "Server offline"
        case .updateNeeded: return "Update needed"
        case .online: return "Server online"
        }
    }

    private var statusColor: NSColor {
        state.serverOnline ? .secondaryLabelColor : .systemOrange
    }

    private func renderUnpaired(into stack: NSStackView) {
        add(sectionTitle("Connect with your partner"), to: stack)
        if isEnteringCode {
            let field = NSTextField(string: codeDraft)
            field.placeholderString = "6-character code"
            field.font = .monospacedSystemFont(ofSize: 14, weight: .regular)
            field.delegate = self
            field.setAccessibilityLabel("Partner code")
            codeField = field
            add(field, to: stack)
            add(row([
                button("Connect", style: .prominent) { [weak self] in
                    guard let self else { return }
                    let code = self.codeField?.stringValue ?? self.codeDraft
                    self.perform { try await self.client.joinPairing(code: code) }
                },
                button("Back") { [weak self] in self?.isEnteringCode = false; self?.refresh() }
            ]), to: stack)
            add(label("Use the one-time code from your partner.", secondary: true), to: stack)
        } else {
            add(row([
                button("Create code", style: .prominent) { [weak self] in self?.perform { try await self?.client.createPairing() } },
                button("Enter code") { [weak self] in
                    guard let self else { return }
                    self.isEnteringCode = true
                    self.codeDraft = ""
                    self.actionError = nil
                    self.refresh()
                }
            ]), to: stack)
        }
    }

    private func renderPairing(into stack: NSStackView) {
        if !state.pairingEmojis.isEmpty {
            add(sectionTitle("Check the emoji"), to: stack)
        } else if state.pairingRole == .creator {
            add(sectionTitle("Share your code"), to: stack)
            if let code = state.pairingCode {
                let codeLabel = NSTextField(labelWithString: code)
                codeLabel.font = .monospacedSystemFont(ofSize: 24, weight: .medium)
                codeLabel.alignment = .center
                codeLabel.widthAnchor.constraint(equalToConstant: 310).isActive = true
                add(codeLabel, to: stack)
                add(label("One-time code · expires in 10 minutes", secondary: true), to: stack)
                add(row([
                    button("Copy") {
                        NSPasteboard.general.clearContents()
                        NSPasteboard.general.setString(code, forType: .string)
                    },
                    button("Refresh") { [weak self] in self?.perform { try await self?.client.createPairing() } },
                    button("Cancel") { [weak self] in self?.perform { await self?.client.cancelPairing() } }
                ]), to: stack)
            } else {
                add(label("Generating a one-time code…", secondary: true), to: stack)
                add(button("Cancel") { [weak self] in self?.perform { await self?.client.cancelPairing() } }, to: stack)
            }
        } else if state.error == "Code not valid" {
            add(sectionTitle("Code not valid"), to: stack)
            add(label("Ask your partner for a new code.", secondary: true), to: stack)
            add(button("Try another code") { [weak self] in
                guard let self else { return }
                self.isEnteringCode = true
                self.perform { await self.client.cancelPairing() }
            }, to: stack)
        } else {
            add(sectionTitle("Enter your partner’s code"), to: stack)
            add(label("Waiting for the pairing check…", secondary: true), to: stack)
            add(button("Cancel") { [weak self] in self?.perform { await self?.client.cancelPairing() } }, to: stack)
        }

        if !state.pairingEmojis.isEmpty {
            let emojiLabel = NSTextField(labelWithString: state.pairingEmojis.joined(separator: "  "))
            emojiLabel.font = .systemFont(ofSize: 30)
            emojiLabel.alignment = .center
            emojiLabel.widthAnchor.constraint(equalToConstant: 310).isActive = true
            add(emojiLabel, to: stack)
            add(label("Compare these four emoji on both computers.", secondary: true), to: stack)
            add(row([
                button("They match", style: .prominent) { [weak self] in self?.perform { try await self?.client.confirmPairing() } },
                button("Cancel") { [weak self] in self?.perform { await self?.client.cancelPairing() } }
            ]), to: stack)
        }
    }

    private func renderPaired(into stack: NSStackView) {
        if let supportId = state.supportId {
            let supportLabel = NSTextField(labelWithString: "Support ID: \(Client.formattedSupportId(supportId))")
            supportLabel.isSelectable = true
            add(supportLabel, to: stack)
        }
        let messageRow = NSStackView()
        messageRow.orientation = .horizontal
        messageRow.alignment = .top
        messageRow.spacing = 12
        let avatar = NSImageView(image: avatarImage(state.avatar == "heart" ? "♡" : state.avatar, size: 48))
        avatar.imageScaling = .scaleProportionallyUpOrDown
        avatar.setContentHuggingPriority(.required, for: .horizontal)
        avatar.widthAnchor.constraint(equalToConstant: 48).isActive = true
        avatar.heightAnchor.constraint(equalToConstant: 48).isActive = true
        let content = NSStackView()
        content.orientation = .vertical
        content.alignment = .leading
        content.spacing = 5
        let text = NSTextField(wrappingLabelWithString: state.message?.text ?? "No message yet.")
        text.font = .systemFont(ofSize: 14)
        text.maximumNumberOfLines = 4
        text.lineBreakMode = .byWordWrapping
        text.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
        let time = state.message.map { DateFormatter.localizedString(from: Date(timeIntervalSince1970: TimeInterval($0.sentAt) / 1_000), dateStyle: .medium, timeStyle: .short) } ?? "A little note will appear here."
        content.addArrangedSubview(text)
        content.addArrangedSubview(label(time, secondary: true))
        messageRow.addArrangedSubview(avatar)
        messageRow.addArrangedSubview(content)
        add(messageRow, to: stack)

        if state.hasPendingSend { add(label("Sending…", secondary: true), to: stack) }
        let clear = button("Clear") { [weak self] in self?.perform { try await self?.client.clearMessage() } }
        clear.isEnabled = state.message != nil
        add(clear, to: stack)

        // A zero-sized text view cannot be clicked, so give it the box's size up front.
        let editor = NSTextView(frame: NSRect(x: 0, y: 0, width: 318, height: 64))
        editor.minSize = NSSize(width: 0, height: 64)
        editor.maxSize = NSSize(width: CGFloat.greatestFiniteMagnitude, height: CGFloat.greatestFiniteMagnitude)
        editor.autoresizingMask = [.width]
        editor.string = messageDraft
        editor.delegate = self
        editor.font = .systemFont(ofSize: 13)
        editor.isRichText = false
        editor.allowsUndo = true
        editor.isVerticallyResizable = true
        editor.isHorizontallyResizable = false
        editor.textContainer?.widthTracksTextView = true
        editor.textContainerInset = NSSize(width: 5, height: 5)
        editor.setAccessibilityLabel("Message")
        let scroll = NSScrollView()
        scroll.hasVerticalScroller = true
        scroll.borderType = .bezelBorder
        scroll.documentView = editor
        scroll.heightAnchor.constraint(equalToConstant: 64).isActive = true
        add(scroll, to: stack)
        messageEditor = editor

        add(label("Only your latest message is kept.", secondary: true), to: stack)

        let counter = NSTextField(labelWithString: "\(messageDraft.count) / 150")
        counter.identifier = NSUserInterfaceItemIdentifier("messageCounter")
        counter.textColor = .secondaryLabelColor
        let send = button("Send message", style: .prominent) { [weak self] in self?.sendDraft() }
        send.identifier = NSUserInterfaceItemIdentifier("messageSend")
        send.isEnabled = !messageDraft.isEmpty && messageDraft.count <= 150
        counterField = counter
        sendButton = send
        add(row([counter, send]), to: stack)

        add(sectionTitle("Partner avatar"), to: stack)
        let choices = NSStackView()
        choices.orientation = .horizontal
        choices.spacing = 8
        for choice in ["🐻", "🐰", "🐱", "🌷"] {
            let avatarButton = button(choice, style: choice == state.avatar ? .selected : .regular) { [weak self] in
                self?.perform { try await self?.client.setAvatar(choice) }
            }
            avatarButton.setAccessibilityLabel("Partner avatar \(choice)")
            choices.addArrangedSubview(avatarButton)
        }
        add(choices, to: stack)

        if unlinkConfirmation {
            add(label("This can’t be undone. You’ll need to pair again.", secondary: false), to: stack)
            add(row([
                button("Confirm unlink", style: .destructive) { [weak self] in
                    guard let self else { return }
                    self.unlinkConfirmation = false
                    self.perform { try await self.client.unlink() }
                },
                button("Cancel") { [weak self] in self?.unlinkConfirmation = false; self?.refresh() }
            ]), to: stack)
        } else {
            add(button("Unlink") { [weak self] in
                self?.unlinkConfirmation = true
                self?.refresh()
            }, to: stack)
        }
    }

    private func sendDraft() {
        guard !messageDraft.isEmpty, messageDraft.count <= 150 else { return }
        let text = messageDraft
        perform {
            try await self.client.send(text)
            // The redraw reads the editor back into the draft, so clear both.
            await MainActor.run { self.messageEditor?.string = ""; self.messageDraft = "" }
        }
    }

    private func updateCounterAndSendState() {
        counterField?.stringValue = "\(messageDraft.count) / 150"
        sendButton?.isEnabled = !messageDraft.isEmpty && messageDraft.count <= 150
    }

    private func perform(_ operation: @escaping () async throws -> Void) {
        actionError = nil
        Task { @MainActor in
            do { try await operation() }
            catch ClientCommandError.invalidCode { actionError = "Code not valid" }
            catch { actionError = "Could not complete that action." }
            let latest = await client.state
            state = latest
            refresh()
        }
    }

    private func refresh() {
        guard isViewLoaded, let scroll = view as? NSScrollView,
              let stack = scroll.documentView?.subviews.first(where: { $0 is NSStackView }) as? NSStackView else { return }
        render(into: stack)
    }

    /// Sizes the popover to its content; taller content scrolls.
    private func fitHeight(to stack: NSStackView) {
        stack.layoutSubtreeIfNeeded()
        let height = min(max(stack.fittingSize.height + 32, 160), 600)
        heightConstraint?.constant = height
        preferredContentSize = NSSize(width: 350, height: height)
    }

    private func add(_ view: NSView, to stack: NSStackView) {
        view.setContentHuggingPriority(.required, for: .vertical)
        stack.addArrangedSubview(view)
        // Constrain after adding: the two views need a common ancestor.
        if view !== stack { view.widthAnchor.constraint(lessThanOrEqualTo: stack.widthAnchor).isActive = true }
    }

    private func row(_ views: [NSView]) -> NSStackView {
        let stack = NSStackView(views: views)
        stack.orientation = .horizontal
        stack.alignment = .centerY
        stack.spacing = 8
        return stack
    }

    private func label(_ text: String, secondary: Bool) -> NSTextField {
        let result = NSTextField(wrappingLabelWithString: text)
        result.font = .systemFont(ofSize: 12)
        result.textColor = secondary ? .secondaryLabelColor : .labelColor
        result.maximumNumberOfLines = 0
        return result
    }

    private func sectionTitle(_ text: String) -> NSTextField {
        let result = NSTextField(labelWithString: text)
        result.font = .systemFont(ofSize: 13, weight: .semibold)
        return result
    }

    private func button(_ title: String, style: ButtonStyle = .regular, action: @escaping () -> Void) -> ActionButton {
        let result = ActionButton(title: title, target: nil, action: nil)
        result.actionHandler = action
        result.target = result
        result.action = #selector(ActionButton.invoke(_:))
        switch style {
        case .regular: result.bezelStyle = .rounded
        case .prominent: result.bezelStyle = .rounded; result.controlSize = .large
        case .selected: result.bezelStyle = .rounded; result.contentTintColor = .systemPink
        case .destructive: result.bezelStyle = .rounded; result.contentTintColor = .systemRed
        }
        return result
    }

    private enum ButtonStyle { case regular, prominent, selected, destructive }
}

final class ActionButton: NSButton {
    var actionHandler: (() -> Void)?

    @objc func invoke(_ sender: Any?) { actionHandler?() }
}

private func avatarImage(_ symbol: String, size: CGFloat) -> NSImage {
    let image = NSImage(size: NSSize(width: size, height: size))
    image.lockFocus()
    NSColor(calibratedRed: 0.93, green: 0.78, blue: 0.83, alpha: 1).setFill()
    NSBezierPath(ovalIn: NSRect(x: 0, y: 0, width: size, height: size)).fill()
    let attributes: [NSAttributedString.Key: Any] = [
        .font: NSFont.systemFont(ofSize: size * 0.56),
        .foregroundColor: NSColor.labelColor
    ]
    let text = symbol as NSString
    let textSize = text.size(withAttributes: attributes)
    text.draw(at: NSPoint(x: (size - textSize.width) / 2, y: (size - textSize.height) / 2 - size * 0.03), withAttributes: attributes)
    image.unlockFocus()
    image.isTemplate = false
    return image
}

let app = NSApplication.shared
app.setActivationPolicy(.accessory)
// Top-level code runs on the main thread; app.run() must not be deferred to a Task or the process exits.
MainActor.assumeIsolated {
    let delegate = AppDelegate()
    AppBootstrap.delegate = delegate
    app.delegate = delegate
    app.run()
}
