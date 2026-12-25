import Foundation
import Security

public protocol PairTraceCleanup: Sendable {
    func clearPairTraces() throws
}

public struct NullPairTraceCleanup: PairTraceCleanup {
    public init() {}
    public func clearPairTraces() throws {}
}

/// Removes pair-related files while leaving the state file and own preferences intact.
public struct FilePairTraceCleanup: PairTraceCleanup {
    private let profile: String
    private let applicationSupportRoot: URL
    private let cachesRoot: URL
    private let temporaryRoot: URL

    public init(
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default",
        applicationSupportRoot: URL? = nil, cachesRoot: URL? = nil,
        temporaryRoot: URL = FileManager.default.temporaryDirectory
    ) {
        self.profile = StorageProfile.component(profile)
        self.applicationSupportRoot =
            applicationSupportRoot
            ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        self.cachesRoot = cachesRoot ?? FileManager.default.urls(for: .cachesDirectory, in: .userDomainMask)[0]
        self.temporaryRoot = temporaryRoot
    }

    public func clearPairTraces() throws {
        let fm = FileManager.default
        let profileFolder =
            applicationSupportRoot
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
            .appendingPathComponent(profile, isDirectory: true)
        if fm.fileExists(atPath: profileFolder.path) {
            let names = try fm.contentsOfDirectory(atPath: profileFolder.path)
            for name in names where Self.isTraceFile(name) {
                try fm.removeItem(at: profileFolder.appendingPathComponent(name))
            }
        }

        let notificationFaces =
            cachesRoot
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
            .appendingPathComponent("NotificationFaces", isDirectory: true)
            .appendingPathComponent(profile, isDirectory: true)
        if fm.fileExists(atPath: notificationFaces.path) { try fm.removeItem(at: notificationFaces) }

        // The app only creates these named scratch folders. Never sweep another app's temp files.
        for name in [
            "\(AppStorageIdentity.supportFolderName)-\(profile)",
            "\(AppStorageIdentity.bundleIdentifier)-\(profile)",
        ] {
            let url = temporaryRoot.appendingPathComponent(name, isDirectory: true)
            if fm.fileExists(atPath: url.path) { try fm.removeItem(at: url) }
        }
    }

    private static func isTraceFile(_ name: String) -> Bool {
        if ["events.log", "events.log.1", "debug.log"].contains(name) { return true }
        return ["state.json", "secrets.json", "secrets.backup.json", "events.log", "debug.log"].contains { target in
            if name == "\(target).tmp" || name == ".\(target).tmp"
                || name.hasPrefix("\(target).") && name.hasSuffix(".tmp")
            {
                return true
            }
            let prefix = ".\(target)."
            guard name.hasPrefix(prefix) else { return false }
            let suffix = String(name.dropFirst(prefix.count))
            if suffix.hasSuffix(".tmp") { return true }
            return (6...32).contains(suffix.count)
                && suffix.unicodeScalars.allSatisfy {
                    CharacterSet.alphanumerics.contains($0)
                }
        }
    }
}

public protocol LegacyKeychainEraser: Sendable {
    func erase(profile: String) throws
}

public struct NullLegacyKeychainEraser: LegacyKeychainEraser {
    public init() {}
    public func erase(profile: String) throws {}
}

/// Erases generic passwords belonging to earlier Mac profiles.
public struct KeychainLegacySecretEraser: LegacyKeychainEraser {
    public init() {}

    public static func isLegacyService(_ service: String) -> Bool {
        service.hasPrefix("io.github.neelapatel.littlehearts.")
            && service != "io.github.neelapatel.littlehearts.trial"
            && !service.hasPrefix("io.github.neelapatel.littlehearts.trial.")
    }

    public func erase(profile: String) throws {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecReturnAttributes as String: true,
            kSecMatchLimit as String: kSecMatchLimitAll,
        ]
        var result: CFTypeRef?
        let status = SecItemCopyMatching(query as CFDictionary, &result)
        if status == errSecItemNotFound { return }
        guard status == errSecSuccess else { throw LegacyKeychainCleanupError.status(status) }
        let items = result as? [[String: Any]] ?? []
        let services = Set(items.compactMap { $0[kSecAttrService as String] as? String }.filter(Self.isLegacyService))
        for service in services {
            let deletion: [String: Any] = [
                kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service,
            ]
            let deleted = SecItemDelete(deletion as CFDictionary)
            guard deleted == errSecSuccess || deleted == errSecItemNotFound else {
                throw LegacyKeychainCleanupError.status(deleted)
            }
        }
    }
}

public enum LegacyKeychainCleanup {
    public static func eraser() -> any LegacyKeychainEraser {
        if !AppStorageIdentity.isRelease { return NullLegacyKeychainEraser() }
        return KeychainLegacySecretEraser()
    }
}

public enum LegacyKeychainCleanupError: Error { case status(OSStatus) }

/// Deletes only Little Hearts paths under caller-supplied roots. Suitable for temp-folder tests.
public enum UninstallCleanup {
    public static func remove(
        roots: [URL], bundleIdentifier: String,
        keychain: any LegacyKeychainEraser = NullLegacyKeychainEraser(),
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default", keep: Bool = false
    ) throws {
        guard !bundleIdentifier.isEmpty, bundleIdentifier != ".", bundleIdentifier != "..",
            bundleIdentifier.allSatisfy({ $0.isASCII && ($0.isLetter || $0.isNumber || ".-".contains($0)) })
        else {
            throw UninstallCleanupError.invalidBundleIdentifier
        }
        if !AppStorageIdentity.isRelease && bundleIdentifier == "io.github.neelapatel.littlehearts" {
            throw UninstallCleanupError.invalidBundleIdentifier
        }
        let fm = FileManager.default
        let names = [
            AppStorageIdentity.supportFolderName,
            bundleIdentifier,
            "\(bundleIdentifier).plist",
            "\(bundleIdentifier).binarycookies",
            "\(bundleIdentifier).savedState",
            "\(AppStorageIdentity.supportFolderName)-\(StorageProfile.component(profile))",
            "\(bundleIdentifier)-\(StorageProfile.component(profile))",
        ]
        var firstError: Error?
        for root in roots {
            for name in names {
                let target = root.appendingPathComponent(name)
                do {
                    if keep && name == "\(bundleIdentifier).plist" { continue }
                    if keep && name == AppStorageIdentity.supportFolderName
                        && root.lastPathComponent == "Application Support"
                    {
                        if fm.fileExists(atPath: target.path) {
                            for entry in try fm.contentsOfDirectory(atPath: target.path) {
                                let item = target.appendingPathComponent(entry)
                                if entry == "highest-version" { continue }
                                if entry == StorageProfile.component(profile) {
                                    for child in try fm.contentsOfDirectory(atPath: item.path)
                                    where child != "state.json" && child != "secrets.json"
                                        && child != "secrets.backup.json"
                                    { try fm.removeItem(at: item.appendingPathComponent(child)) }
                                    for child in try fm.contentsOfDirectory(atPath: item.path)
                                    where child.hasSuffix(".bad") {
                                        try fm.removeItem(at: item.appendingPathComponent(child))
                                    }
                                } else {
                                    try fm.removeItem(at: item)
                                }
                            }
                        }
                    } else if fm.fileExists(atPath: target.path) {
                        try fm.removeItem(at: target)
                    }
                } catch { if firstError == nil { firstError = error } }
            }
            let byHost = root.appendingPathComponent("ByHost", isDirectory: true)
            if let entries = try? fm.contentsOfDirectory(atPath: byHost.path) {
                for name in entries where name.hasPrefix(bundleIdentifier + ".") && name.hasSuffix(".plist") {
                    let suffix = String(name.dropFirst(bundleIdentifier.count + 1).dropLast(6))
                    guard UUID(uuidString: suffix) != nil else { continue }
                    do { try fm.removeItem(at: byHost.appendingPathComponent(name)) } catch {
                        if firstError == nil { firstError = error }
                    }
                }
            }
        }
        do { try keychain.erase(profile: profile) } catch { if firstError == nil { firstError = error } }
        if let firstError { throw firstError }
    }
}

public enum UninstallCleanupError: Error { case invalidBundleIdentifier }
