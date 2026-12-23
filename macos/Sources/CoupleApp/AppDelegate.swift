import AppKit
import Combine
import LittleHeartsCore
import SwiftUI

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSPopoverDelegate {
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private var model: AppModel!
    private var hostingController: NSHostingController<PanelRootView>!
    private var stateSubscription: AnyCancellable?
    private var dismissWindows: [NSWindow] = []
    private var keyMonitor: Any?
    private var currentDockVisibility: Bool?

    func applicationDidFinishLaunching(_ notification: Notification) {
        do { model = AppModel(client: try Client.persistent()) }
        catch { fatalError("Little Hearts could not start its local storage.") }
        applyDockVisibility(model.showInDock)

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.target = self
            button.action = #selector(statusItemAction(_:))
            button.sendAction(on: [.leftMouseUp, .rightMouseUp])
            button.identifier = NSUserInterfaceItemIdentifier("littleHeartsStatusItem")
            button.toolTip = "Little Hearts"
        }

        // The popover follows the SwiftUI content's own size.
        hostingController = NSHostingController(rootView: PanelRootView(model: model))
        hostingController.sizingOptions = [.preferredContentSize]
        popover.contentViewController = hostingController
        popover.behavior = .transient
        popover.delegate = self
        installPanelEscapeMonitor()
        installEditMenu()

        stateSubscription = model.$state.combineLatest(model.$menuBarIconOnly, model.$showInDock)
            .sink { [weak self] state, iconOnly, showInDock in
                self?.updateStatusItem(state, iconOnly: iconOnly)
                self?.applyDockVisibility(showInDock)
                self?.applyTheme(state.theme)
            }
        model.start()
    }

    func applicationWillTerminate(_ notification: Notification) {
        if let keyMonitor { NSEvent.removeMonitor(keyMonitor) }
        guard let client = model?.client else { return }
        Task { await client.stop() }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        guard model?.showInDock == true else { return true }
        showPopover()
        return false
    }

    @objc private func statusItemAction(_ sender: Any?) {
        guard let button = statusItem.button else { return }
        if let event = NSApp.currentEvent, event.type == .rightMouseUp {
            showStatusMenu(for: button, event: event)
        } else {
            togglePopover()
        }
    }

    private func togglePopover() {
        if popover.isShown { popover.performClose(nil) }
        else { showPopover() }
    }

    private func showPopover() {
        guard let button = statusItem.button else { return }
        if popover.isShown {
            NSApp.activate(ignoringOtherApps: true)
            popover.contentViewController?.view.window?.makeKeyAndOrderFront(nil)
            return
        }
        applyTheme(model.state.theme)
        popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
        NSApp.activate(ignoringOtherApps: true)
        guard let window = popover.contentViewController?.view.window else { return }
        window.level = .statusBar
        window.makeKey()
        coverScreens()
        // Nothing starts focused, except the code boxes, which are only for typing.
        DispatchQueue.main.async { [weak self] in
            if self?.model.screen != .enterCode { window.makeFirstResponder(nil) }
        }
    }

    /// Light, Dark or following the system. A popover otherwise takes its look from the
    /// menu bar it hangs from, so it is set explicitly.
    private func applyTheme(_ theme: AppTheme) {
        let name: NSAppearance.Name? = theme == .light ? .aqua : theme == .dark ? .darkAqua : nil
        NSApp.appearance = name.flatMap(NSAppearance.init(named:))
        popover.appearance = NSApp.effectiveAppearance
    }

    private func applyDockVisibility(_ visible: Bool) {
        guard currentDockVisibility != visible else { return }
        currentDockVisibility = visible
        // The panel stays where it is; closing and reopening it here leaves a stuck window.
        _ = NSApp.setActivationPolicy(visible ? .regular : .accessory)
        DispatchQueue.main.async { [weak self] in
            guard let self, self.popover.isShown else { return }
            NSApp.activate(ignoringOtherApps: true)
            self.popover.contentViewController?.view.window?.makeKey()
        }
    }

    private func installPanelEscapeMonitor() {
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self,
                  event.keyCode == 53,
                  self.popover.isShown,
                  let panelWindow = self.popover.contentViewController?.view.window,
                  event.window === panelWindow else { return event }

            let responder = panelWindow.firstResponder
            if let textInput = responder as? NSTextInputClient, textInput.hasMarkedText() {
                return event
            }
            if responder is NSTextField || responder is NSTextView || responder is PanelCodeInputResponder {
                panelWindow.makeFirstResponder(nil)
            } else {
                self.popover.performClose(nil)
            }
            return nil
        }
    }

    /// A click outside the panel only closes it: these clear windows take the click, so it
    /// never reaches the desktop (which would "show desktop") or another app.
    private func coverScreens() {
        removeCovers()
        for screen in NSScreen.screens {
            var frame = screen.frame
            frame.size.height = screen.visibleFrame.maxY - frame.minY  // leave the menu bar usable
            let window = NSWindow(contentRect: frame, styleMask: .borderless, backing: .buffered, defer: false)
            window.isReleasedWhenClosed = false
            window.animationBehavior = .none
            window.backgroundColor = NSColor.black.withAlphaComponent(0.001)
            window.isOpaque = false
            window.hasShadow = false
            window.level = .floating
            window.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
            window.contentView = DismissView { [weak self] in self?.popover.performClose(nil) }
            window.orderFrontRegardless()
            dismissWindows.append(window)
        }
    }

    private func removeCovers() {
        dismissWindows.forEach { $0.orderOut(nil) }
        dismissWindows = []
    }

    func popoverDidClose(_ notification: Notification) {
        // After the current event, so the click that closed the panel is still taken.
        DispatchQueue.main.async { [weak self] in
            if self?.popover.isShown == false { self?.removeCovers() }
        }
    }

    private func showStatusMenu(for button: NSStatusBarButton, event: NSEvent) {
        let menu = NSMenu()
        menu.addItem(item("Open", selector: #selector(openPanel)))
        menu.addItem(item("Settings…", selector: #selector(openSettings)))
        menu.addItem(.separator())
        menu.addItem(item("Quit Little Hearts", selector: #selector(quit)))
        NSMenu.popUpContextMenu(menu, with: event, for: button)
    }

    private func item(_ title: String, selector: Selector) -> NSMenuItem {
        let result = NSMenuItem(title: title, action: selector, keyEquivalent: "")
        result.target = self
        result.identifier = NSUserInterfaceItemIdentifier("statusMenu-\(title)")
        return result
    }

    @objc private func openPanel() { togglePopover() }

    @objc private func openSettings() {
        model.screen = .settings
        if !popover.isShown { togglePopover() }
    }

    @objc private func quit() { NSApp.terminate(nil) }

    private func updateStatusItem(_ state: CoupleUIState, iconOnly: Bool) {
        guard let button = statusItem.button else { return }
        let avatar = state.avatar == "heart" ? "❤️" : state.avatar
        button.image = avatarImage(avatar, size: 19)
        // The partner's message, else their name, else just the icon.
        var text = state.message?.text ?? (state.isPaired && !iconOnly ? state.partnerName : "")
        if text.count > 30 { text = String(text.prefix(30)) + "…" }
        button.imagePosition = text.isEmpty ? .imageOnly : .imageLeading
        button.title = text.isEmpty ? "" : "  \(text)"
        button.setAccessibilityLabel("Little Hearts, \(state.partnerName): \(state.message?.text ?? "no message")")
        button.toolTip = "Little Hearts · \(state.partnerName)"
    }

    private func installEditMenu() {
        let mainMenu = NSMenu()
        let editItem = NSMenuItem(title: "Edit", action: nil, keyEquivalent: "")
        let editMenu = NSMenu(title: "Edit")
        editMenu.addItem(NSMenuItem(title: "Cut", action: #selector(NSText.cut(_:)), keyEquivalent: "x"))
        editMenu.addItem(NSMenuItem(title: "Copy", action: #selector(NSText.copy(_:)), keyEquivalent: "c"))
        editMenu.addItem(NSMenuItem(title: "Paste", action: #selector(NSText.paste(_:)), keyEquivalent: "v"))
        editMenu.addItem(.separator())
        editMenu.addItem(NSMenuItem(title: "Select All", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a"))
        for menuItem in editMenu.items { menuItem.keyEquivalentModifierMask = .command }
        editItem.submenu = editMenu
        mainMenu.addItem(editItem)
        NSApp.mainMenu = mainMenu
    }
}

@MainActor
private func avatarImage(_ emoji: String, size: CGFloat) -> NSImage {
    let image = NSImage(size: NSSize(width: size, height: size))
    image.lockFocus()
    NSColor(AppPalette.accent).setFill()
    NSBezierPath(ovalIn: NSRect(x: 0, y: 0, width: size, height: size)).fill()
    let attributes: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: size * 0.58)]
    let text = emoji as NSString
    let textSize = text.size(withAttributes: attributes)
    text.draw(at: NSPoint(x: (size - textSize.width) / 2, y: (size - textSize.height) / 2), withAttributes: attributes)
    image.unlockFocus()
    image.isTemplate = false
    return image
}

private final class DismissView: NSView {
    let dismiss: () -> Void
    init(dismiss: @escaping () -> Void) { self.dismiss = dismiss; super.init(frame: .zero) }
    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError("init(coder:) is not supported") }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with event: NSEvent) { dismiss() }
    override func rightMouseDown(with event: NSEvent) { dismiss() }
}
