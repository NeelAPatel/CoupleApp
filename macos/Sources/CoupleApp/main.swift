import AppKit
import LittleHeartsCore

/// Like the Windows app: with no COUPLE_PROFILE, each extra running copy takes the next
/// free slot (default, default-2, …) and so keeps its own pairing and files.
private func claimProfileSlot() {
    guard ProcessInfo.processInfo.environment["COUPLE_PROFILE"] == nil else { return }
    let folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
    try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    for slot in 1...16 {
        let path = folder.appendingPathComponent("slot-\(slot).lock").path
        let file = open(path, O_CREAT | O_RDWR | O_CLOEXEC, 0o600)
        if file < 0 { return }
        // The lock is held until this process exits.
        if flock(file, LOCK_EX | LOCK_NB) == 0 {
            if slot > 1 { setenv("COUPLE_PROFILE", "default-\(slot)", 1) }
            return
        }
        close(file)
    }
}

claimProfileSlot()

MainActor.assumeIsolated {
    let app = NSApplication.shared
    app.setActivationPolicy(.accessory)
    let delegate = AppDelegate()
    app.delegate = delegate
    withExtendedLifetime(delegate) { app.run() }  // app.delegate is weak
}
