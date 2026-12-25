import AppKit
import Combine
import CoreGraphics
import LittleHeartsCore
import QuartzCore
import ServiceManagement
import SwiftUI

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSPopoverDelegate {
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private let notificationService = NotificationService()
    private let animationOverlay = AnimationOverlayController()
    private var settingsWindow: NSWindow?
    private var model: AppModel!
    private var hostingController: PanelHostingController!
    private var stateSubscription: AnyCancellable?
    private var dismissWindows: [NSWindow] = []
    private var isStatusMenuOpen = false
    private var keyMonitor: Any?
    private var currentDockVisibility: Bool?
    private var measuredContentHeight: CGFloat?
    private var lastAppliedTheme: AppTheme?
    private let panelWidth: CGFloat = 360
    private var popoverInsets = NSEdgeInsets()
    private var landingBadgeSuppressed = false
    private weak var appSettingsItem: NSMenuItem?
    private var uninstallInProgress = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        do { model = AppModel(client: try Client.persistent()) } catch {
            let alert = NSAlert()
            alert.alertStyle = .critical
            alert.messageText = "\(AppStorageIdentity.displayName) could not open its local storage."
            alert.informativeText =
                "Check access to your files and try again. \(AppStorageIdentity.displayName) will now quit."
            NSApp.activate()
            alert.runModal()
            NSApp.terminate(nil)
            return
        }
        DebugTrace.start()
        model.onOpenSettings = { [weak self] in self?.showSettingsWindow() }
        model.onIncomingAnimation = { [weak self] style in self?.playAnimation(style, isIncomingMessage: true) }
        model.onTestAnimation = { [weak self] style in self?.playAnimation(style, isIncomingMessage: false) }
        model.onPrivateModeChanged = { [weak self] enabled in
            guard let self else { return }
            if enabled {
                self.notificationService.removeAllLittleHeartsNotifications()
                self.animationOverlay.closeIncomingMessageAnimation()
            }
            self.updateStatusItem(
                self.model.state, iconOnly: self.model.menuBarIconOnly,
                widthLimit: self.model.menuBarWidthLimit)
        }
        animationOverlay.onFinish = { [weak self] in
            guard let self, self.landingBadgeSuppressed else { return }
            self.landingBadgeSuppressed = false
            self.updateStatusItem(
                self.model.state, iconOnly: self.model.menuBarIconOnly,
                widthLimit: self.model.menuBarWidthLimit)
        }
        notificationService.onOpenPanel = { [weak self] in self?.showPopover() }
        notificationService.isPanelOpen = { [weak self] in self?.popover.isShown ?? false }
        notificationService.isPrivateMode = { [weak self] in self?.model.privateMode ?? false }
        notificationService.onPermissionChanged = { [weak self] available in
            self?.model.setNotificationPermission(available: available)
        }
        model.onNotificationsEnabledChanged = { [weak self] enabled in
            guard let self else { return }
            if enabled {
                self.notificationService.requestAuthorization()
            } else {
                self.notificationService.removeAllLittleHeartsNotifications()
            }
        }
        model.onNotificationTest = { [weak self] in
            guard let self else { return }
            guard !self.model.privateMode else { return }
            self.notificationService.deliverTest(
                preferences: self.model.notificationPreferences,
                partnerName: self.model.state.partnerName,
                partnerAvatar: self.model.state.avatar)
        }
        model.onIncomingNotification = { [weak self] id, decision in
            self?.notificationService.deliverMessage(id: id, decision: decision)
        }
        model.onRemoveMessageNotification = { [weak self] in self?.notificationService.removeMessage() }
        model.onClearStaleNotifications = { [weak self] in
            self?.notificationService.removeAllLittleHeartsNotifications()
        }
        model.onUnlinked = { [weak self] in
            DebugTrace.stopAndErase()
            self?.notificationService.removeAllLittleHeartsNotifications()
        }
        model.onUninstall = { [weak self] keepPairing in self?.uninstallLittleHearts(keepPairing: keepPairing) }
        model.onRefreshNotificationAuthorization = { [weak self] in self?.notificationService.refreshAuthorization() }
        notificationService.configure()
        applyDockVisibility(model.showInDock)

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.target = self
            button.action = #selector(statusItemAction(_:))
            button.sendAction(on: [.leftMouseUp, .rightMouseDown])
            button.identifier = NSUserInterfaceItemIdentifier("littleHeartsStatusItem")
            button.toolTip = AppStorageIdentity.displayName
        }

        hostingController = PanelHostingController(
            rootView: PanelRootView(model: model) { [weak self] height in
                self?.updatePopoverContentHeight(height)
            })
        hostingController.onLayout = { [weak self] in self?.updatePopoverInsets() }
        hostingController.sizingOptions = []
        popover.contentViewController = hostingController
        popover.animates = true
        popover.hasFullSizeContent = true
        popover.behavior = .transient
        popover.delegate = self
        installPanelEscapeMonitor()
        installEditMenu()

        let basicMenuSettings = model.$menuBarIconOnly.combineLatest(model.$menuBarWidthLimit)
            .combineLatest(model.$showInDock)
        let menuSettings = basicMenuSettings.combineLatest(model.$menuBarCircleEnabled)
            .combineLatest(model.$menuBarCircleColor)
        stateSubscription = model.$state.combineLatest(menuSettings)
            .sink { [weak self] state, settings in
                let ((((iconOnly, widthLimit), showInDock), circleEnabled), circleColor) = settings
                self?.updateStatusItem(
                    state, iconOnly: iconOnly, widthLimit: widthLimit,
                    circleEnabled: circleEnabled, circleColor: circleColor)
                self?.updateSettingsAvailability(isPaired: state.isPaired)
                self?.applyDockVisibility(showInDock)
                self?.applyTheme(state.theme)
            }
        model.start()
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        guard let client = model?.client else { return .terminateNow }
        // Nothing here may wait on the main actor: if `terminate` was called from a main-actor task, AppKit's
        // wait loop runs inside that task, so only run loop blocks still get through.
        var replied = false
        let reply: @Sendable () -> Void = {
            RunLoop.main.perform(inModes: [.common, .modalPanel]) {
                MainActor.assumeIsolated {
                    guard !replied else { return }
                    replied = true
                    NSApp.reply(toApplicationShouldTerminate: true)
                }
            }
            CFRunLoopWakeUp(CFRunLoopGetMain())
        }
        Task.detached {
            await client.quit()
            await client.stop()
            reply()
        }
        DispatchQueue.global().asyncAfter(deadline: .now() + 3, execute: reply)
        return .terminateLater
    }

    func applicationWillTerminate(_ notification: Notification) {
        animationOverlay.close()
        if let keyMonitor { NSEvent.removeMonitor(keyMonitor) }
    }

    private func uninstallLittleHearts(keepPairing: Bool) {
        guard !uninstallInProgress else { return }
        uninstallInProgress = true
        Task { @MainActor [weak self] in
            guard let self, let client = self.model?.client else { return }
            let unlinked = keepPairing ? true : await client.unlinkForUninstall(timeout: 5)
            do {
                if keepPairing {
                    try await client.keepPairingForUninstall()
                } else {
                    await client.prepareForUninstall()
                }
            } catch {
                self.uninstallInProgress = false
                let alert = NSAlert()
                alert.alertStyle = .critical
                alert.messageText = "Uninstall didn't finish."
                alert.informativeText =
                    "\(AppStorageIdentity.displayName) could not prepare its local data: \(error.localizedDescription)"
                NSApp.activate()
                alert.runModal()
                return
            }
            if !keepPairing && !unlinked {
                let alert = NSAlert()
                alert.alertStyle = .warning
                alert.messageText = "Your partner may stay linked for up to 30 days."
                let paths = await client.uninstallCleanupFailurePaths()
                let pathDetails =
                    paths.isEmpty ? "" : "\n\nFiles that could not be removed:\n" + paths.joined(separator: "\n")
                alert.informativeText =
                    "\(AppStorageIdentity.displayName) could not confirm the unlink or remove all local recovery files. Your local data will still be erased."
                    + pathDetails
                NSApp.activate()
                alert.runModal()
            }

            if keepPairing { self.model.rememberStartAtLoginForReinstall() }
            var cleanupErrors: [Error] = []
            if AppStorageIdentity.supportsLoginItem && SMAppService.mainApp.status != .notRegistered {
                do { try await SMAppService.mainApp.unregister() } catch { cleanupErrors.append(error) }
            }

            let bundleIdentifier = Bundle.main.bundleIdentifier ?? AppStorageIdentity.bundleIdentifier
            self.notificationService.removeAllLittleHeartsNotifications()
            DebugTrace.stopAndErase()

            do {
                try UninstallCleanup.remove(
                    roots: Self.uninstallRoots(), bundleIdentifier: bundleIdentifier,
                    keychain: LegacyKeychainCleanup.eraser(),
                    profile: ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default", keep: keepPairing)
            } catch { cleanupErrors.append(error) }

            guard Bundle.main.bundleURL.pathExtension == "app" else {
                self.showUninstallError(recycleFailed: true, errors: cleanupErrors)
                return
            }
            NSWorkspace.shared.recycle([Bundle.main.bundleURL]) { [weak self] _, recycleError in
                Task { @MainActor [weak self] in
                    guard let self else { return }
                    var errors = cleanupErrors
                    if let recycleError { errors.append(recycleError) }
                    if !errors.isEmpty {
                        self.showUninstallError(recycleFailed: recycleError != nil, errors: errors)
                    }
                    if !keepPairing {
                        UserDefaults.standard.removePersistentDomain(forName: bundleIdentifier)
                        UserDefaults.standard.synchronize()
                    }
                    do {
                        try UninstallCleanup.remove(
                            roots: Self.uninstallRoots(), bundleIdentifier: bundleIdentifier, keep: keepPairing)
                    } catch {
                        self.showUninstallError(recycleFailed: false, errors: [error])
                    }
                    _exit(0)
                }
            }
        }
    }

    private func showUninstallError(recycleFailed: Bool, errors: [Error]) {
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = "Uninstall didn't finish."
        alert.informativeText =
            errors.first.map { "Some items could not be removed: \($0.localizedDescription)" }
            ?? "\(AppStorageIdentity.displayName) could not be moved to the Trash."
        alert.addButton(withTitle: "OK")
        alert.runModal()
    }

    private static func uninstallRoots() -> [URL] {
        let fm = FileManager.default
        let library = fm.homeDirectoryForCurrentUser.appendingPathComponent("Library", isDirectory: true)
        return [
            fm.urls(for: .applicationSupportDirectory, in: .userDomainMask).first,
            fm.urls(for: .cachesDirectory, in: .userDomainMask).first,
            library.appendingPathComponent("Preferences", isDirectory: true),
            library.appendingPathComponent("Saved Application State", isDirectory: true),
            library.appendingPathComponent("HTTPStorages", isDirectory: true),
            library.appendingPathComponent("Logs", isDirectory: true),
            library.appendingPathComponent("Containers", isDirectory: true),
            fm.temporaryDirectory,
        ].compactMap { $0 }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        guard model?.showInDock == true else { return true }
        showPopover()
        return false
    }

    @objc private func statusItemAction(_ sender: Any?) {
        guard let button = statusItem.button else { return }
        if let event = NSApp.currentEvent, event.type == .rightMouseDown {
            showStatusMenu(for: button, event: event)
        } else {
            togglePopover()
        }
    }

    private func togglePopover() {
        if popover.isShown { popover.performClose(nil) } else { showPopover() }
    }

    private func showPopover() {
        notificationService.removeMessage()
        guard let button = statusItem.button else { return }
        if popover.isShown {
            NSApp.activate(ignoringOtherApps: true)
            popover.contentViewController?.view.window?.makeKeyAndOrderFront(nil)
            NotificationCenter.default.post(name: .focusReplyField, object: nil)
            return
        }
        preparePopoverContentSize()
        applyTheme(model.state.theme)
        popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
        NSApp.activate(ignoringOtherApps: true)
        guard let window = popover.contentViewController?.view.window else { return }
        window.level = .statusBar
        window.makeKey()
        coverScreens()
        // Nothing starts focused, except the code boxes, which are only for typing.
        DispatchQueue.main.async { [weak self] in
            if self?.model.screen == .paired {
                NotificationCenter.default.post(name: .focusReplyField, object: nil)
            } else if self?.model.screen != .enterCode {
                window.makeFirstResponder(nil)
            }
        }
    }

    /// Light, Dark or following the system. A popover otherwise takes its look from the
    /// menu bar it hangs from, so it is set explicitly.
    private func applyTheme(_ theme: AppTheme) {
        let themeChanged = lastAppliedTheme.map { $0 != theme } ?? false
        if themeChanged, popover.isShown,
            let frameView = popover.contentViewController?.view.window?.contentView?.superview
        {
            frameView.wantsLayer = true
            let fade = CATransition()
            fade.type = .fade
            fade.duration = 0.18
            frameView.layer?.add(fade, forKey: "themeFade")
        }
        lastAppliedTheme = theme
        let name: NSAppearance.Name? = theme == .light ? .aqua : theme == .dark ? .darkAqua : nil
        NSApp.appearance = name.flatMap(NSAppearance.init(named:))
        popover.appearance = NSApp.effectiveAppearance
        settingsWindow?.appearance = NSApp.appearance
    }

    private func updatePopoverContentHeight(_ height: CGFloat) {
        guard height.isFinite, height > 0 else { return }
        measuredContentHeight = height
        // NSPopover only animates a size set outside SwiftUI's layout pass.
        DispatchQueue.main.async { [weak self] in self?.setPopoverContentHeight(height) }
    }

    /// Kept after closing, so the next opening doesn't start small and then grow.
    private func updatePopoverInsets() {
        let insets = hostingController.view.safeAreaInsets
        guard insets.top > 0 else { return }
        popoverInsets = insets
        if let measuredContentHeight { updatePopoverContentHeight(measuredContentHeight) }
    }

    private func preparePopoverContentSize() {
        let hostingView = hostingController.view
        hostingView.setFrameSize(
            NSSize(
                width: panelWidth + popoverInsets.left + popoverInsets.right, height: max(hostingView.frame.height, 1)))
        hostingView.layoutSubtreeIfNeeded()

        let fittedHeight = hostingView.fittingSize.height
        if fittedHeight.isFinite, fittedHeight > 0 {
            setPopoverContentHeight(fittedHeight)
        } else if let measuredContentHeight {
            setPopoverContentHeight(measuredContentHeight)
        }
    }

    private func setPopoverContentHeight(_ height: CGFloat) {
        // With full size content the popover's size includes its border and arrow, which SwiftUI
        // reports as safe area once the panel is on screen.
        let insets = popoverInsets
        let contentSize = NSSize(
            width: panelWidth + insets.left + insets.right,
            height: max(height, 1) + insets.top + insets.bottom)
        guard
            abs(popover.contentSize.height - contentSize.height) > 0.5
                || abs(popover.contentSize.width - contentSize.width) > 0.5
        else { return }
        popover.contentSize = contentSize
    }

    private func applyDockVisibility(_ visible: Bool) {
        guard currentDockVisibility != visible else { return }
        currentDockVisibility = visible
        // The panel stays where it is; closing and reopening it here leaves a stuck window.
        _ = NSApp.setActivationPolicy(visible ? .regular : .accessory)
        DispatchQueue.main.async { [weak self] in
            guard let self else { return }
            NSApp.activate(ignoringOtherApps: true)
            if self.settingsWindow?.isVisible == true {
                self.settingsWindow?.makeKeyAndOrderFront(nil)
            } else if self.popover.isShown {
                self.popover.contentViewController?.view.window?.makeKey()
            }
        }
    }

    private func installPanelEscapeMonitor() {
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self,
                event.keyCode == 53,
                self.popover.isShown,
                let panelWindow = self.popover.contentViewController?.view.window,
                event.window === panelWindow
            else { return event }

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

    func popoverWillClose(_ notification: Notification) {
        DebugTrace.log("popover.willClose")
    }

    func popoverDidClose(_ notification: Notification) {
        DebugTrace.log("popover.didClose")
        // After the current event, so the click that closed the panel is still taken.
        DispatchQueue.main.async { [weak self] in
            guard let self, !self.popover.isShown else { return }
            self.removeCovers()
            self.giveFocusBack()
        }
    }

    /// Give focus back to the app underneath. Staying active with no window made the
    /// next open flash that app. A save panel keeps us in front.
    private func giveFocusBack() {
        // Hiding the app would close the status menu; it calls this again once it closes.
        if !isStatusMenuOpen, !popover.isShown, settingsWindow?.isVisible != true,
            NSApp.isActive, !NSApp.windows.contains(where: { $0 is NSSavePanel && $0.isVisible })
        {
            NSApp.hide(nil)
        }
    }

    private func showStatusMenu(for button: NSStatusBarButton, event: NSEvent) {
        let menu = NSMenu()
        menu.addItem(item("Open", selector: #selector(openPanel)))
        if model.state.isPaired {
            menu.addItem(item("Settings…", selector: #selector(openSettings)))
            menu.addItem(.separator())
        }
        let privateModeItem = item(
            "Private mode", selector: #selector(togglePrivateMode),
            identifier: "statusMenu-Private mode")
        privateModeItem.state = model.privateMode ? .on : .off
        menu.addItem(privateModeItem)
        menu.addItem(.separator())
        let suffix = Bundle.main.object(forInfoDictionaryKey: "TrayBuildLabelSuffix") as? String ?? ""
        menu.addItem(
            item(
                "Quit \(AppStorageIdentity.displayName)\(suffix)", selector: #selector(quit),
                identifier: "statusMenu-Quit Little Hearts"))
        isStatusMenuOpen = true
        NSMenu.popUpContextMenu(menu, with: event, for: button)  // returns when the menu closes
        isStatusMenuOpen = false
        // After the chosen item has run, so a window it opens keeps the focus.
        DispatchQueue.main.async { [weak self] in self?.giveFocusBack() }
    }

    private func item(_ title: String, selector: Selector, identifier: String? = nil) -> NSMenuItem {
        let result = NSMenuItem(title: title, action: selector, keyEquivalent: "")
        result.target = self
        result.identifier = NSUserInterfaceItemIdentifier(identifier ?? "statusMenu-\(title)")
        return result
    }

    @objc private func openPanel() { togglePopover() }

    @objc private func openSettings() { showSettingsWindow() }

    @objc private func togglePrivateMode() { model.privateMode.toggle() }

    private func playAnimation(_ style: MessageAnimation, isIncomingMessage: Bool) {
        guard let button = statusItem.button,
            statusItem.isVisible,
            // False when the menu bar is hidden (full screen) or the item has no room.
            button.window?.occlusionState.contains(.visible) == true
        else { return }
        if isIncomingMessage && popover.isShown { return }
        guard
            animationOverlay.play(
                style, partnerEmoji: model.state.avatar, below: button,
                isIncomingMessage: isIncomingMessage,
                keepsLandedHeart: isIncomingMessage && (model.menuBarIconOnly || model.privateMode))
        else { return }
        if isIncomingMessage, style == .land, model.menuBarIconOnly || model.privateMode {
            landingBadgeSuppressed = true
            updateStatusItem(model.state, iconOnly: model.menuBarIconOnly, widthLimit: model.menuBarWidthLimit)
        }
    }

    private func showSettingsWindow() {
        guard model.state.isPaired else { return }
        if settingsWindow == nil {
            let window = NSWindow(
                contentRect: NSRect(x: 0, y: 0, width: 560, height: 390),
                styleMask: [.titled, .closable, .miniaturizable],
                backing: .buffered, defer: false)
            window.title = "Us"
            window.toolbarStyle = .preference
            window.setContentSize(NSSize(width: 500, height: 330))
            window.isReleasedWhenClosed = false
            window.setFrameAutosaveName("LittleHeartsSettings")
            window.contentViewController = SettingsTabViewController(model: model)
            window.center()
            settingsWindow = window
        }
        if popover.isShown { popover.performClose(nil) }
        NSApp.activate(ignoringOtherApps: true)
        settingsWindow?.makeKeyAndOrderFront(nil)
        DispatchQueue.main.async { [weak self] in self?.settingsWindow?.makeFirstResponder(nil) }
    }

    @objc private func quit() { NSApp.terminate(nil) }

    private func updateStatusItem(
        _ state: CoupleUIState, iconOnly: Bool, widthLimit: Int,
        circleEnabled: Bool? = nil, circleColor: Color? = nil
    ) {
        let circleEnabled = circleEnabled ?? model.menuBarCircleEnabled
        let circleColor = circleColor ?? model.menuBarCircleColor
        guard let button = statusItem.button else { return }
        let avatarOnly = iconOnly || model.privateMode
        let avatar = state.avatar == "heart" ? "❤️" : state.avatar
        button.image = avatarImage(
            avatar, size: 19,
            badgeHeart: avatarOnly && state.message != nil && !landingBadgeSuppressed,
            circleEnabled: circleEnabled, circleColor: circleColor)
        animationOverlay.takeOverAvatar(of: button)
        var text = state.isPaired && !avatarOnly ? (state.message?.text ?? "") : ""
        if text.count > widthLimit { text = String(text.prefix(max(0, widthLimit - 1))) + "…" }
        button.imagePosition = text.isEmpty ? .imageOnly : .imageLeading
        button.title = text.isEmpty ? "" : "  \(text)"
        if avatarOnly {
            button.setAccessibilityLabel(
                "\(AppStorageIdentity.displayName), Avatar only, \(state.message == nil ? "no message" : "new message")"
            )
            button.toolTip = "\(AppStorageIdentity.displayName) — Avatar only"
        } else {
            button.setAccessibilityLabel(
                text.isEmpty
                    ? (state.message == nil
                        ? "\(AppStorageIdentity.displayName), no message"
                        : "\(AppStorageIdentity.displayName), new message")
                    : "\(AppStorageIdentity.displayName), \(text)")
            button.toolTip = AppStorageIdentity.displayName
        }
    }

    private func installEditMenu() {
        let mainMenu = NSMenu()
        let appItem = NSMenuItem(title: AppStorageIdentity.displayName, action: nil, keyEquivalent: "")
        let appMenu = NSMenu(title: AppStorageIdentity.displayName)
        let settingsItem = NSMenuItem(title: "Settings…", action: #selector(openSettings), keyEquivalent: ",")
        settingsItem.target = self
        settingsItem.keyEquivalentModifierMask = .command
        appMenu.addItem(settingsItem)
        appSettingsItem = settingsItem
        appItem.submenu = appMenu
        mainMenu.addItem(appItem)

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
        updateSettingsAvailability(isPaired: model.state.isPaired)
    }

    private func updateSettingsAvailability(isPaired: Bool) {
        appSettingsItem?.isHidden = !isPaired
        guard !isPaired, let window = settingsWindow, window.isVisible else { return }
        if let sheet = window.attachedSheet {
            window.endSheet(sheet, returnCode: .cancel)
            sheet.close()
        }
        window.close()
    }
}

@MainActor
private func avatarImage(
    _ emoji: String?, size: CGFloat, badgeHeart: Bool = false,
    circleEnabled: Bool = true, circleColor: Color = AppPalette.accent
) -> NSImage {
    let image = NSImage(size: NSSize(width: size, height: size))
    image.lockFocus()
    if circleEnabled {
        NSColor(circleColor).withAlphaComponent(0.35).setFill()
        NSBezierPath(ovalIn: NSRect(x: 0, y: 0, width: size, height: size)).fill()
    }
    if let emoji, !emoji.isEmpty {
        let attributes: [NSAttributedString.Key: Any] = [
            .font: NSFont.systemFont(ofSize: size * (circleEnabled ? 0.58 : 0.8))
        ]
        let text = emoji as NSString
        let textSize = text.size(withAttributes: attributes)
        text.draw(
            at: NSPoint(x: (size - textSize.width) / 2, y: (size - textSize.height) / 2), withAttributes: attributes)
    }
    if emoji == nil || emoji == "" {
        let inset = size * (circleEnabled ? 0.2 : 0.1)
        defaultAvatarImage()?.draw(in: NSRect(x: inset, y: inset, width: size - 2 * inset, height: size - 2 * inset))
    }
    if badgeHeart {
        let config = NSImage.SymbolConfiguration(pointSize: size * 0.42, weight: .bold)
            .applying(NSImage.SymbolConfiguration(paletteColors: [.systemPink]))
        let heart = NSImage(systemSymbolName: "heart.fill", accessibilityDescription: nil)?
            .withSymbolConfiguration(config)
        heart?.draw(in: NSRect(x: size * 0.57, y: 0, width: size * 0.45, height: size * 0.45))
    }
    image.unlockFocus()
    image.isTemplate = false
    return image
}

private final class DismissView: NSView {
    let dismiss: () -> Void
    init(dismiss: @escaping () -> Void) {
        self.dismiss = dismiss
        super.init(frame: .zero)
    }
    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError("init(coder:) is not supported") }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with event: NSEvent) {
        DebugTrace.log("dismissCover.click")
        dismiss()
    }
    override func rightMouseDown(with event: NSEvent) { dismiss() }
}

/// A popover's border and arrow are only known once it's on screen, as the view's safe area.
final class PanelHostingController: NSHostingController<PanelRootView> {
    var onLayout: () -> Void = {}

    override func viewDidLayout() {
        super.viewDidLayout()
        onLayout()
    }
}
