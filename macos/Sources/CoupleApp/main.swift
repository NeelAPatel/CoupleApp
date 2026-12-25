import AppKit
import LittleHeartsCore

/// Like the Windows app: with no COUPLE_PROFILE, each extra running copy takes the next
/// free slot (default, default-2, …) and so keeps its own pairing and files.
private func claimProfileSlot() -> Bool {
    if !AppStorageIdentity.isRelease && ProcessInfo.processInfo.environment["COUPLE_PROFILE"] != nil { return true }
    let folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
    try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
    for slot in 1...(AppStorageIdentity.isRelease ? 1 : 16) {
        let path = folder.appendingPathComponent("slot-\(slot).lock").path
        let file = open(path, O_CREAT | O_RDWR | O_CLOEXEC, 0o600)
        if file < 0 { return false }
        // The lock is held until this process exits.
        if flock(file, LOCK_EX | LOCK_NB) == 0 {
            if slot > 1 { setenv("COUPLE_PROFILE", "default-\(slot)", 1) }
            return true
        }
        close(file)
    }
    return false
}

if AppStorageIdentity.isRelease {
    if !InstallGuard.installed(bundle: Bundle.main.bundleURL, home: FileManager.default.homeDirectoryForCurrentUser) {
        let alert = NSAlert()
        alert.messageText = "Move \(AppStorageIdentity.displayName) to Applications before opening it."
        alert.runModal()
        exit(1)
    }
}
let supportFolder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
    .appendingPathComponent(AppStorageIdentity.supportFolderName)
try? FileManager.default.createDirectory(at: supportFolder, withIntermediateDirectories: true)
let marker = supportFolder.appendingPathComponent("highest-version")
let currentVersion = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? ""
let previousVersion = try? String(contentsOf: marker, encoding: .utf8)
if InstallGuard.isDowngrade(current: currentVersion, marker: previousVersion) {
    let alert = NSAlert()
    alert.messageText = "Install the newer version of \(AppStorageIdentity.displayName)."
    alert.runModal()
    exit(1)
}
if !claimProfileSlot() {
    let alert = NSAlert()
    alert.messageText = "\(AppStorageIdentity.displayName) is already running or cannot open its storage."
    alert.runModal()
    exit(1)
}

if ReleaseVersion(currentVersion) != nil {
    try? currentVersion.write(to: marker, atomically: true, encoding: .utf8)
}

MainActor.assumeIsolated {
    let app = NSApplication.shared
    app.setActivationPolicy(.accessory)
    let delegate = AppDelegate()
    app.delegate = delegate
    withExtendedLifetime(delegate) { app.run() }  // app.delegate is weak
}
