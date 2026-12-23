import AppKit
import Combine
import LittleHeartsCore
import SwiftUI

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private var model: AppModel!
    private var hostingController: NSHostingController<PanelRootView>!
    private var stateSubscription: AnyCancellable?

    func applicationDidFinishLaunching(_ notification: Notification) {
        do { model = AppModel(client: try Client.persistent()) }
        catch { fatalError("Little Hearts could not start its local storage.") }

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
        installEditMenu()

        stateSubscription = model.$state.sink { [weak self] state in self?.updateStatusItem(state) }
        model.start()
    }

    func applicationWillTerminate(_ notification: Notification) {
        guard let client = model?.client else { return }
        Task { await client.stop() }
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
        guard let button = statusItem.button else { return }
        if popover.isShown { popover.performClose(nil) }
        else {
            popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
            NSApp.activate(ignoringOtherApps: true)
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

    private func updateStatusItem(_ state: CoupleUIState) {
        guard let button = statusItem.button else { return }
        let avatar = state.avatar == "heart" ? "❤️" : state.avatar
        button.image = avatarImage(avatar, size: 19)
        button.imagePosition = .imageLeading
        let message = state.message?.text ?? "Little Hearts"
        button.title = "  \(message.count > 30 ? String(message.prefix(30)) + "…" : message)"
        button.setAccessibilityLabel("Little Hearts, \(state.partnerName): \(message)")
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
