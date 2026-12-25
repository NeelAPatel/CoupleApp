import Foundation

public enum InstallGuard {
    public static func installed(bundle: URL, home: URL) -> Bool {
        let parent = bundle.standardizedFileURL.deletingLastPathComponent().path
        return parent == "/Applications"
            || parent == home.appendingPathComponent("Applications").standardizedFileURL.path
    }

    public static func isDowngrade(current: String, marker: String?) -> Bool {
        guard let current = ReleaseVersion(current), let marker, let previous = ReleaseVersion(marker) else {
            return false
        }
        return current < previous
    }

    public static func shouldRegister(choice: Bool?, versionChanged: Bool, missing: Bool, installed: Bool) -> Bool {
        choice == true && versionChanged && missing && installed
    }
}
