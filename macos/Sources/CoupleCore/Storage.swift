import Foundation
import Security

public protocol SecretStore: Sendable {
    func data(forKey key: String) throws -> Data?
    func set(_ data: Data, forKey key: String) throws
    func remove(_ key: String) throws
}

public final class MemorySecretStore: SecretStore, @unchecked Sendable {
    private let lock = NSLock()
    private var values: [String: Data] = [:]

    public init() {}
    public func data(forKey key: String) throws -> Data? { lock.lock(); defer { lock.unlock() }; return values[key] }
    public func set(_ data: Data, forKey key: String) throws { lock.lock(); defer { lock.unlock() }; values[key] = data }
    public func remove(_ key: String) throws { lock.lock(); defer { lock.unlock() }; values.removeValue(forKey: key) }
}

public struct KeychainSecretStore: SecretStore {
    public let service: String

    public init(profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default") {
        service = "io.github.neelapatel.littlehearts.\(StorageProfile.component(profile))"
    }

    public func data(forKey key: String) throws -> Data? {
        var query = baseQuery(key)
        query[kSecReturnData as String] = true
        query[kSecMatchLimit as String] = kSecMatchLimitOne
        var result: CFTypeRef?
        let status = SecItemCopyMatching(query as CFDictionary, &result)
        if status == errSecItemNotFound { return nil }
        guard status == errSecSuccess, let data = result as? Data else { throw StorageError.keychain(status) }
        return data
    }

    public func set(_ data: Data, forKey key: String) throws {
        let query = baseQuery(key)
        let attributes: [String: Any] = [
            kSecValueData as String: data,
            kSecAttrAccessible as String: kSecAttrAccessibleWhenUnlockedThisDeviceOnly
        ]
        let status = SecItemUpdate(query as CFDictionary, attributes as CFDictionary)
        if status == errSecItemNotFound {
            var insert = query
            attributes.forEach { insert[$0.key] = $0.value }
            let addStatus = SecItemAdd(insert as CFDictionary, nil)
            guard addStatus == errSecSuccess else { throw StorageError.keychain(addStatus) }
        } else if status != errSecSuccess { throw StorageError.keychain(status) }
    }

    public func remove(_ key: String) throws {
        let status = SecItemDelete(baseQuery(key) as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound else { throw StorageError.keychain(status) }
    }

    private func baseQuery(_ key: String) -> [String: Any] {
        [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service, kSecAttrAccount as String: key]
    }
}

public protocol ClientStateStore: Sendable {
    func load() throws -> PersistedClientState
    func save(_ state: PersistedClientState) throws
    func clear() throws
}

public struct PersistedClientState: Codable, Sendable, Equatable {
    public var message: MessageContent?
    public var messageID: String?
    public var messageWatermark: Int64?
    public var pending: PendingMessage?
    public var shownIDs: [String]
    public var avatar: String
    public var unlinkPending: Bool
    public var supportId: String?

    public init(message: MessageContent? = nil, messageID: String? = nil, messageWatermark: Int64? = nil,
                pending: PendingMessage? = nil, shownIDs: [String] = [], avatar: String = "heart", unlinkPending: Bool = false,
                supportId: String? = nil) {
        self.message = message
        self.messageID = messageID
        self.messageWatermark = messageWatermark
        self.pending = pending
        self.shownIDs = shownIDs
        self.avatar = avatar
        self.unlinkPending = unlinkPending
        self.supportId = supportId
    }
}

public struct PendingMessage: Codable, Sendable, Equatable {
    public let id: String
    public let content: MessageContent
    public let box: String
    public init(id: String, content: MessageContent, box: String) { self.id = id; self.content = content; self.box = box }
}

public final class MemoryClientStateStore: ClientStateStore, @unchecked Sendable {
    private let lock = NSLock()
    private var value = PersistedClientState()
    public init() {}
    public func load() throws -> PersistedClientState { lock.lock(); defer { lock.unlock() }; return value }
    public func save(_ state: PersistedClientState) throws { lock.lock(); defer { lock.unlock() }; value = state }
    public func clear() throws { lock.lock(); defer { lock.unlock() }; value = PersistedClientState() }
}

public struct FileClientStateStore: ClientStateStore {
    public let fileURL: URL
    private let lock = NSLock()

    public init(profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default",
                directory: URL? = nil) throws {
        let base = directory ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("io.github.neelapatel.littlehearts", isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
        fileURL = folder.appendingPathComponent("state.json")
    }

    public func load() throws -> PersistedClientState {
        lock.lock(); defer { lock.unlock() }
        guard FileManager.default.fileExists(atPath: fileURL.path) else { return PersistedClientState() }
        return try JSONDecoder().decode(PersistedClientState.self, from: Data(contentsOf: fileURL))
    }

    public func save(_ state: PersistedClientState) throws {
        lock.lock(); defer { lock.unlock() }
        let data = try JSONEncoder().encode(state)
        try data.write(to: fileURL, options: .atomic)
        try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: fileURL.path)
    }

    public func clear() throws {
        lock.lock(); defer { lock.unlock() }
        try? FileManager.default.removeItem(at: fileURL)
    }
}

public enum StorageProfile {
    public static func component(_ profile: String) -> String {
        let clean = String(profile.map { $0.isASCII && ($0.isLetter || $0.isNumber || "-_.".contains($0)) ? $0 : "_" })
        return clean.isEmpty ? "default" : String(clean.prefix(80))
    }
}

public protocol EventLog: Sendable {
    func record(_ event: String, id: String?)
    func export() throws -> Data
}

public struct NullEventLog: EventLog {
    public init() {}
    public func record(_ event: String, id: String?) {}
    public func export() throws -> Data { Data() }
}

/// Accepts only fixed event labels and UUID message identifiers; caller supplied text is never written.
public final class FileEventLog: EventLog, @unchecked Sendable {
    public let fileURL: URL
    private let lock = NSLock()
    private let cap = 200 * 1024
    private let events: Set<String> = ["connect", "ready", "disconnect", "error", "pair_start", "pair_join", "pair_step", "pair_done", "pair_failed", "unlink", "message_sent", "message_acked", "message_received"]

    public init(profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default", directory: URL? = nil) throws {
        let base = directory ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("io.github.neelapatel.littlehearts", isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        fileURL = folder.appendingPathComponent("events.log")
    }

    public func record(_ event: String, id: String? = nil) {
        guard events.contains(event) else { return }
        let safeID = id.flatMap { UUID(uuidString: $0)?.uuidString.lowercased() }
        let stamp = ISO8601DateFormatter().string(from: Date())
        let line = "\(stamp) \(event)\(safeID.map { " id=\($0)" } ?? "")\n"
        lock.lock(); defer { lock.unlock() }
        var data = (try? Data(contentsOf: fileURL)) ?? Data()
        data.append(Data(line.utf8))
        if data.count > cap {
            let start = data.count - cap
            if let newline = data[start...].firstIndex(of: 10) { data = Data(data[(newline + 1)...]) }
            else { data = Data(data.suffix(cap)) }
        }
        try? data.write(to: fileURL, options: .atomic)
    }

    public func export() throws -> Data {
        lock.lock(); defer { lock.unlock() }
        return (try? Data(contentsOf: fileURL)) ?? Data()
    }
}

public enum StorageError: Swift.Error { case keychain(OSStatus) }
