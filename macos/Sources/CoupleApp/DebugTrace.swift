import AppKit
import CoreGraphics
import LittleHeartsCore

/// All diagnostic resources are created only after the explicit environment opt-in.
@MainActor
final class DebugTrace {
    static let enabled = ProcessInfo.processInfo.environment["LITTLEHEARTS_DEBUG"] == "1"
    private static var instance: DebugTrace?
    private static var stopped = false
    private var observers: [NSObjectProtocol] = []
    private var mouseMonitor: Any?
    private var file: FileHandle?
    private let clock = ISO8601DateFormatter()
    private var clickID = 0
    private var pickID = 0

    private init() {
        clock.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        let profile = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default"
        let folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first?
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
            .appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        if let folder {
            try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            try? FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
            let url = folder.appendingPathComponent("debug.log")
            if !FileManager.default.fileExists(atPath: url.path) {
                FileManager.default.createFile(atPath: url.path, contents: nil, attributes: [.posixPermissions: 0o600])
            }
            file = try? FileHandle(forWritingTo: url)
        } else {
            file = nil
        }
    }

    private static var trace: DebugTrace {
        if let instance { return instance }
        let value = DebugTrace()
        instance = value
        return value
    }

    static func log(_ event: String, _ fields: @autoclosure () -> String = "") {
        guard enabled, !stopped else { return }
        trace.write(event, fields())
    }

    private func write(_ event: String, _ fields: String) {
        guard let file else { return }
        let line = "\(clock.string(from: Date())) \(event) \(fields)\n"
        do {
            try file.seekToEnd()
            try file.write(contentsOf: Data(line.utf8))
        } catch { /* Diagnostics must not interrupt the app. */  }
    }

    static func start() {
        guard enabled else { return }
        let value = trace
        guard value.observers.isEmpty else { return }
        for (name, event) in [
            (NSApplication.didBecomeActiveNotification, "app.didBecomeActive"),
            (NSApplication.didResignActiveNotification, "app.didResignActive"),
            (NSWindow.didBecomeKeyNotification, "window.didBecomeKey"),
            (NSWindow.didResignKeyNotification, "window.didResignKey"),
        ] {
            value.observers.append(
                NotificationCenter.default.addObserver(forName: name, object: nil, queue: .main) { note in
                    MainActor.assumeIsolated {
                        log(event, "windowClass=\(note.object.map { String(describing: type(of: $0)) } ?? "nil")")
                    }
                })
        }
        value.mouseMonitor = NSEvent.addLocalMonitorForEvents(matching: .leftMouseDown) { event in
            MainActor.assumeIsolated {
                let point = event.window?.convertPoint(toScreen: event.locationInWindow) ?? event.locationInWindow
                log(
                    "mouse.leftDown",
                    "windowClass=\(event.window.map { String(describing: type(of: $0)) } ?? "nil") screenPoint=\(NSStringFromPoint(point))"
                )
            }
            return event
        }
    }

    static func stopAndErase() {
        stopped = true
        guard let value = instance else { return }
        for observer in value.observers { NotificationCenter.default.removeObserver(observer) }
        value.observers.removeAll()
        if let mouseMonitor = value.mouseMonitor { NSEvent.removeMonitor(mouseMonitor) }
        value.mouseMonitor = nil
        try? value.file?.close()
        value.file = nil
        let profile = StorageProfile.component(ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default")
        let url = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
            .appendingPathComponent(profile, isDirectory: true)
            .appendingPathComponent("debug.log")
        try? FileManager.default.removeItem(at: url)
        instance = nil
    }

    static func state(_ event: String, view: NSTextView?, result: Bool? = nil) {
        guard enabled else { return }
        let window = view?.window
        let context = view?.inputContext
        log(
            event,
            "active=\(NSApp.isActive) key=\(window?.isKeyWindow ?? false) windowVisible=\(window?.isVisible ?? false) windowNumber=\(window?.windowNumber ?? -1) contextPresent=\(context != nil) level=\(window?.level.rawValue ?? 0) firstResponder=\(window?.firstResponder.map { String(describing: type(of: $0)) } ?? "nil") currentContextIsReceiver=\(context != nil && NSTextInputContext.current === context) result=\(result.map(String.init) ?? "nil")"
        )
    }

    private static func windows() -> [[String: Any]] {
        CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]]
            ?? []
    }

    static func acceptedPick(_ view: NSTextView) {
        guard enabled else { return }
        trace.pickID += 1
        let id = trace.pickID
        let click = trace.clickID
        let window = view.window
        state("receiver.acceptedPick", view: view)
        for delay in [100, 500, 1500] {
            DispatchQueue.main.asyncAfter(deadline: .now() + .milliseconds(delay)) { [weak view, weak window] in
                state("receiver.snapshot.pick\(id).\(delay)ms", view: view)
                let snapshot = windows()
                var panelCount = 0
                for info in snapshot {
                    let owner = info[kCGWindowOwnerName as String] as? String ?? ""
                    let isPanel =
                        owner.localizedCaseInsensitiveContains("Character")
                        || owner.localizedCaseInsensitiveContains("Emoji")
                    if isPanel { panelCount += 1 }
                    let number = info[kCGWindowNumber as String] as? Int ?? -1
                    guard isPanel || number == window?.windowNumber else { continue }
                    // Never read window titles or text from the receiver.
                    let bounds = info[kCGWindowBounds as String] as? [String: Any] ?? [:]
                    let rect = CGRect(dictionaryRepresentation: bounds as CFDictionary) ?? .zero
                    log(
                        "window.snapshot.afterPick",
                        "pick=\(id) click=\(click) delayMs=\(delay) role=\(isPanel ? "characterPanel" : "receiverWindow") number=\(number) layer=\(info[kCGWindowLayer as String] as? Int ?? 0) bounds=\(NSStringFromRect(rect))"
                    )
                }
                log(
                    "receiver.pickSummary",
                    "pick=\(id) click=\(click) delayMs=\(delay) snapshotCount=\(snapshot.count) panelCount=\(panelCount) windowPresent=\(window != nil) windowVisible=\(window?.isVisible ?? false) windowKey=\(window?.isKeyWindow ?? false) receiverPresent=\(view != nil)"
                )
            }
        }
    }

    static func click(_ view: NSTextView?) {
        guard enabled else { return }
        trace.clickID += 1
        let id = trace.clickID
        let initial = Set(windows().compactMap { $0[kCGWindowNumber as String] as? Int })
        state("avatar.before", view: view)
        if let view, let window = view.window {
            log(
                "receiver.frame",
                "click=\(id) screenRect=\(NSStringFromRect(window.convertToScreen(view.convert(view.bounds, to: nil))))"
            )
        }
        for delay in [50, 100, 300, 600, 1000, 2000] {
            DispatchQueue.main.asyncAfter(deadline: .now() + .milliseconds(delay)) { [weak view] in
                state("avatar.snapshot.click\(id).\(delay)ms", view: view)
                for info in windows() {
                    let number = info[kCGWindowNumber as String] as? Int ?? -1
                    let owner = info[kCGWindowOwnerName as String] as? String ?? ""
                    guard
                        !initial.contains(number) || owner.localizedCaseInsensitiveContains("Character")
                            || owner.localizedCaseInsensitiveContains("Emoji")
                    else { continue }
                    // Deliberately never read kCGWindowName (titles can contain private text).
                    let bounds = info[kCGWindowBounds as String] as? [String: Any] ?? [:]
                    let rect = CGRect(dictionaryRepresentation: bounds as CFDictionary) ?? .zero
                    let safeOwner = owner.replacingOccurrences(of: "\n", with: " ").replacingOccurrences(
                        of: "\r", with: " ")
                    log(
                        "window.snapshot",
                        "click=\(id) delayMs=\(delay) owner=\(String(reflecting: safeOwner)) number=\(number) layer=\(info[kCGWindowLayer as String] as? Int ?? 0) bounds=\(NSStringFromRect(rect))"
                    )
                }
            }
        }
    }
}
