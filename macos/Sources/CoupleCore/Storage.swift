import CryptoKit
import Darwin
import Foundation

public enum AppStorageIdentity {
    #if LITTLEHEARTS_TRIAL
        public static let supportFolderName = "io.github.neelapatel.littlehearts-trial"
        public static let bundleIdentifier = "io.github.neelapatel.littlehearts.trial"
        public static let isTrial = true
        public static let isRelease = false
        public static let supportsLoginItem = true
    #elseif LITTLEHEARTS_RELEASE
        public static let supportFolderName = "io.github.neelapatel.littlehearts"
        public static let bundleIdentifier = "io.github.neelapatel.littlehearts"
        public static let isTrial = false
        public static let isRelease = true
        public static let supportsLoginItem = true
    #else
        public static let supportFolderName = "io.github.neelapatel.littlehearts-test"
        public static let bundleIdentifier = "io.github.neelapatel.littlehearts.dev"
        public static let isTrial = false
        public static let isRelease = false
        public static let supportsLoginItem = false
    #endif
}

public protocol SecretStore: Sendable {
    func data(forKey key: String) throws -> Data?
    func set(_ data: Data, forKey key: String) throws
    func remove(_ key: String) throws
    func removeAll(except keys: Set<String>) throws
}

public enum ClientSecretKey {
    public static let cancelToken = "cancel-token"
}

public final class MemorySecretStore: SecretStore, @unchecked Sendable {
    private let lock = NSLock()
    private var values: [String: Data] = [:]

    public init() {}
    public func data(forKey key: String) throws -> Data? {
        lock.lock()
        defer { lock.unlock() }
        return values[key]
    }
    public func set(_ data: Data, forKey key: String) throws {
        lock.lock()
        defer { lock.unlock() }
        values[key] = data
    }
    public func remove(_ key: String) throws {
        lock.lock()
        defer { lock.unlock() }
        values.removeValue(forKey: key)
    }
    public func removeAll(except keys: Set<String>) throws {
        lock.lock()
        defer { lock.unlock() }
        values = values.filter { keys.contains($0.key) }
    }

}

public final class FileSecretStore: SecretStore, @unchecked Sendable {
    public let fileURL: URL
    public var backupURL: URL { fileURL.deletingLastPathComponent().appendingPathComponent("secrets.backup.json") }
    private static let lock = NSLock()

    public init(
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default",
        directory: URL? = nil
    ) throws {
        let base =
            directory
            ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
        fileURL = folder.appendingPathComponent("secrets.json")
        if FileManager.default.fileExists(atPath: fileURL.path) {
            try Self.protect(fileURL)
        }
        if FileManager.default.fileExists(atPath: backupURL.path) { try Self.protect(backupURL) }
    }

    public func data(forKey key: String) throws -> Data? {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        return try readValues()[key]
    }

    public func set(_ data: Data, forKey key: String) throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        var values = try readValues()
        values[key] = data
        try writeValues(values)
    }

    public func remove(_ key: String) throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        var values = try readValues()
        values.removeValue(forKey: key)
        try writeValues(values)
    }

    public func removeAll(except keys: Set<String>) throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        let values = try readValues().filter { keys.contains($0.key) }
        try writeValues(values)
    }

    /// Removes only the key copy and its set-aside version, for data that loads as unpaired.
    func removeStaleBackup() throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        for url in [backupURL, backupURL.appendingPathExtension("bad")] {
            do { try FileManager.default.removeItem(at: url) } catch {
                if FileManager.default.fileExists(atPath: url.path) { throw error }
            }
        }
    }

    /// Retires recoverable key copies before a pairing is intentionally discarded.
    public func removeBackupAndBadFiles() throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        let fm = FileManager.default
        let folder = fileURL.deletingLastPathComponent()
        for name in (try fm.contentsOfDirectory(atPath: folder.path))
        where name == backupURL.lastPathComponent || name.hasSuffix(".bad") {
            try fm.removeItem(at: folder.appendingPathComponent(name))
        }
    }

    private func readValues() throws -> [String: Data] {
        guard let data = try Self.readExistingFile(fileURL) else { return [:] }
        return try JSONDecoder().decode([String: Data].self, from: data)
    }

    static func readExistingFile(_ url: URL) throws -> Data? {
        var lastError: Error?
        for attempt in 0..<4 {
            do { return try Data(contentsOf: url) } catch {
                if Self.isMissingFile(error) { return nil }
                lastError = error
                if attempt < 3 { Thread.sleep(forTimeInterval: 0.05) }
            }
        }
        throw lastError ?? CocoaError(.fileReadUnknown)
    }

    static func isMissingFile(_ error: Error) -> Bool {
        let nsError = error as NSError
        return nsError.domain == NSCocoaErrorDomain && nsError.code == CocoaError.fileReadNoSuchFile.rawValue
            || nsError.domain == NSPOSIXErrorDomain && nsError.code == ENOENT
    }

    private func writeValues(_ values: [String: Data]) throws {
        let data = try JSONEncoder().encode(values)
        // A dropped or cancelled pairing loses its copy before the main file changes, so it cannot come back.
        if !Self.isLinked(values) { try removeBackup() }
        try AtomicFileWriter.write(data, to: fileURL)
        try Self.protect(fileURL)
        try updateBackup(values)
    }

    private static func isLinked(_ values: [String: Data]) -> Bool {
        values["credentials"] != nil && values[ClientSecretKey.cancelToken] == nil
    }

    private static func isUsable(_ credentials: Data) -> Bool {
        guard let object = try? JSONSerialization.jsonObject(with: credentials) as? [String: Any] else { return false }
        return object["token"] is String && object["privateKey"] is String
            && object["partnerPublicKey"] is String && object["role"] is String
    }

    private func removeBackup() throws {
        if FileManager.default.fileExists(atPath: backupURL.path) {
            try FileManager.default.removeItem(at: backupURL)
        }
    }

    /// Copies only the link, and never replaces a good copy with damaged credentials.
    private func updateBackup(_ values: [String: Data]) throws {
        guard Self.isLinked(values), let credentials = values["credentials"], Self.isUsable(credentials) else { return }
        let keys: Set<String> = ["credentials", "token", "pair-confirming"]
        let backup = try JSONEncoder().encode(values.filter { keys.contains($0.key) })
        try AtomicFileWriter.write(backup, to: backupURL)
        try Self.protect(backupURL)
    }

    func restoreFromBackup() throws -> Bool {
        guard let data = try Self.readExistingFile(backupURL) else { return false }
        let values = try JSONDecoder().decode([String: Data].self, from: data)
        guard Self.isLinked(values), let credentials = values["credentials"], Self.isUsable(credentials) else {
            return false
        }
        try writeValues(values)
        return true
    }

    /// A copy that cannot be decoded or used is set aside; a failure to write the restored file is thrown.
    func restoreOrSetAsideBackup() throws {
        do { if try restoreFromBackup() { return } } catch is DecodingError {}
        try setAsideBadFile(backupURL)
    }

    func writeBackup() throws {
        Self.lock.lock()
        defer { Self.lock.unlock() }
        let values = try readValues()
        if !Self.isLinked(values) { try removeBackup() }
        try updateBackup(values)
    }

    func setAsideBadFile(_ url: URL) throws {
        guard FileManager.default.fileExists(atPath: url.path) else { return }
        let bad = url.appendingPathExtension("bad")
        if FileManager.default.fileExists(atPath: bad.path) { try FileManager.default.removeItem(at: bad) }
        try FileManager.default.moveItem(at: url, to: bad)
    }

    private static func protect(_ url: URL) throws {
        try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: url.path)
        var values = URLResourceValues()
        values.isExcludedFromBackup = true
        var mutableURL = url
        try mutableURL.setResourceValues(values)
    }
}

public protocol ClientStateStore: Sendable {
    func load() throws -> PersistedClientState
    func save(_ state: PersistedClientState) throws
    func clear() throws
}

public enum SendStatus: String, Codable, Sendable { case sending, held, sent, error }
public enum AppTheme: String, Codable, CaseIterable, Sendable {
    case system = "System"
    case light = "Light"
    case dark = "Dark"
}

public struct PersistedClientState: Codable, Sendable, Equatable {
    public var message: MessageContent?
    public var messageID: String?
    public var messageWatermark: Int64?
    public var messageReceivedAt: Int64?
    /// Newest accepted timestamp for sender name/avatar fields.
    public var partnerProfileAt: Int64?
    public var pending: PendingMessage?
    public var lastSentMessage: MessageContent?
    public var lastSentID: String?
    public var lastSentStatus: SendStatus?
    public var shownIDs: [String]
    /// The partner's avatar, as they last sent it. Nil means no valid avatar has arrived.
    public var avatar: String?
    public var ownAvatar: String?
    public var ownName: String?
    public var partnerNameOverride: String?
    public var partnerAvatarOverride: String?
    public var partnerSentName: String?
    public var partnerNameComplete: Bool
    public var theme: AppTheme
    public var autoClearHours: Int
    public var recentEmoji: [String]
    public var unlinkPending: Bool
    public var pairingUnfinished: Bool = false
    public var supportId: String?

    public var partnerName: String { partnerNameOverride ?? partnerSentName ?? "Partner" }
    public var shownPartnerAvatar: String? { partnerAvatarOverride ?? avatar }

    public init(
        message: MessageContent? = nil, messageID: String? = nil, messageWatermark: Int64? = nil,
        messageReceivedAt: Int64? = nil, partnerProfileAt: Int64? = nil, pending: PendingMessage? = nil,
        lastSentMessage: MessageContent? = nil, lastSentID: String? = nil, lastSentStatus: SendStatus? = nil,
        shownIDs: [String] = [], avatar: String? = nil, partnerName: String = "Partner",
        partnerNameComplete: Bool = false, theme: AppTheme = .system, autoClearHours: Int = 0,
        recentEmoji: [String] = [], unlinkPending: Bool = false, supportId: String? = nil, ownAvatar: String? = nil,
        ownName: String? = nil, partnerNameOverride: String? = nil, partnerAvatarOverride: String? = nil,
        partnerSentName: String? = nil
    ) {
        self.ownAvatar = ownAvatar
        self.ownName = ownName.flatMap(MessageContent.normalizedName)
        self.message = message
        self.messageID = messageID
        self.messageWatermark = messageWatermark
        self.messageReceivedAt = messageReceivedAt
        self.partnerProfileAt = partnerProfileAt
        self.pending = pending
        self.lastSentMessage = lastSentMessage
        self.lastSentID = lastSentID
        self.lastSentStatus = lastSentStatus
        self.shownIDs = shownIDs
        self.avatar = avatar
        let legacyOverride = partnerName == "Partner" ? nil : MessageContent.normalizedName(partnerName)
        let cleanOverride = partnerNameOverride.flatMap(MessageContent.normalizedName).flatMap {
            $0 == "Partner" ? nil : $0
        }
        self.partnerNameOverride = cleanOverride ?? legacyOverride
        self.partnerAvatarOverride = partnerAvatarOverride
        self.partnerSentName = partnerSentName.flatMap(MessageContent.normalizedName)
        self.partnerNameComplete = partnerNameComplete
        self.theme = theme
        self.autoClearHours = [0, 1, 8, 24].contains(autoClearHours) ? autoClearHours : 0
        self.recentEmoji = Array(recentEmoji.prefix(12))
        self.unlinkPending = unlinkPending
        self.supportId = supportId
    }

    private enum CodingKeys: String, CodingKey {
        case message, messageID, messageWatermark, messageReceivedAt, partnerProfileAt, pending
        case lastSentMessage, lastSentID, lastSentStatus, shownIDs, avatar, partnerName
        case partnerNameComplete, theme, autoClearHours, recentEmoji, unlinkPending, supportId, ownAvatar
        case ownName, partnerNameOverride, partnerAvatarOverride, partnerSentName, partnerSentAvatar, pairingUnfinished
    }

    public init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        self.init(
            message: try values.decodeIfPresent(MessageContent.self, forKey: .message),
            messageID: try values.decodeIfPresent(String.self, forKey: .messageID),
            messageWatermark: try values.decodeIfPresent(Int64.self, forKey: .messageWatermark),
            messageReceivedAt: try values.decodeIfPresent(Int64.self, forKey: .messageReceivedAt),
            partnerProfileAt: try values.decodeIfPresent(Int64.self, forKey: .partnerProfileAt),
            pending: try values.decodeIfPresent(PendingMessage.self, forKey: .pending),
            lastSentMessage: try values.decodeIfPresent(MessageContent.self, forKey: .lastSentMessage),
            lastSentID: try values.decodeIfPresent(String.self, forKey: .lastSentID),
            lastSentStatus: try? values.decode(SendStatus.self, forKey: .lastSentStatus),
            shownIDs: try values.decodeIfPresent([String].self, forKey: .shownIDs) ?? [],
            avatar: values.contains(.partnerSentAvatar)
                ? try values.decodeIfPresent(String.self, forKey: .partnerSentAvatar)
                : Self.cleanLegacyAvatar(try values.decodeIfPresent(String.self, forKey: .avatar)),
            partnerName: try values.decodeIfPresent(String.self, forKey: .partnerName) ?? "Partner",
            partnerNameComplete: try values.decodeIfPresent(Bool.self, forKey: .partnerNameComplete) ?? false,
            theme: (try? values.decode(AppTheme.self, forKey: .theme)) ?? .system,
            autoClearHours: (try? values.decode(Int.self, forKey: .autoClearHours)) ?? 0,
            recentEmoji: (try? values.decode([String].self, forKey: .recentEmoji)) ?? [],
            unlinkPending: try values.decodeIfPresent(Bool.self, forKey: .unlinkPending) ?? false,
            supportId: try values.decodeIfPresent(String.self, forKey: .supportId),
            ownAvatar: try values.decodeIfPresent(String.self, forKey: .ownAvatar),
            ownName: try values.decodeIfPresent(String.self, forKey: .ownName),
            partnerNameOverride: try values.decodeIfPresent(String.self, forKey: .partnerNameOverride),
            partnerAvatarOverride: try values.decodeIfPresent(String.self, forKey: .partnerAvatarOverride),
            partnerSentName: try values.decodeIfPresent(String.self, forKey: .partnerSentName))
        pairingUnfinished = try values.decodeIfPresent(Bool.self, forKey: .pairingUnfinished) ?? false
    }

    public func encode(to encoder: Encoder) throws {
        var values = encoder.container(keyedBy: CodingKeys.self)
        try values.encodeIfPresent(message, forKey: .message)
        try values.encodeIfPresent(messageID, forKey: .messageID)
        try values.encodeIfPresent(messageWatermark, forKey: .messageWatermark)
        try values.encodeIfPresent(messageReceivedAt, forKey: .messageReceivedAt)
        try values.encodeIfPresent(partnerProfileAt, forKey: .partnerProfileAt)
        try values.encodeIfPresent(pending, forKey: .pending)
        try values.encodeIfPresent(lastSentMessage, forKey: .lastSentMessage)
        try values.encodeIfPresent(lastSentID, forKey: .lastSentID)
        try values.encodeIfPresent(lastSentStatus, forKey: .lastSentStatus)
        try values.encode(shownIDs, forKey: .shownIDs)
        try values.encodeIfPresent(avatar, forKey: .partnerSentAvatar)
        try values.encodeIfPresent(ownAvatar, forKey: .ownAvatar)
        try values.encodeIfPresent(ownName, forKey: .ownName)
        try values.encodeIfPresent(partnerNameOverride, forKey: .partnerNameOverride)
        try values.encodeIfPresent(partnerAvatarOverride, forKey: .partnerAvatarOverride)
        try values.encodeIfPresent(partnerSentName, forKey: .partnerSentName)
        // Keep the old key readable by earlier builds without writing the fallback label.
        try values.encodeIfPresent(partnerNameOverride, forKey: .partnerName)
        try values.encode(partnerNameComplete, forKey: .partnerNameComplete)
        try values.encode(theme, forKey: .theme)
        try values.encode(autoClearHours, forKey: .autoClearHours)
        try values.encode(recentEmoji, forKey: .recentEmoji)
        try values.encode(unlinkPending, forKey: .unlinkPending)
        try values.encode(pairingUnfinished, forKey: .pairingUnfinished)
        try values.encodeIfPresent(supportId, forKey: .supportId)
    }

    private static func cleanLegacyAvatar(_ value: String?) -> String? {
        guard let value, value != "🐻", value != "heart" else { return nil }
        return value
    }
}

public struct PendingMessage: Codable, Sendable, Equatable {
    public let id: String
    public let content: MessageContent
    public let box: String
    public init(id: String, content: MessageContent, box: String) {
        self.id = id
        self.content = content
        self.box = box
    }
}

public final class MemoryClientStateStore: ClientStateStore, @unchecked Sendable {
    private let lock = NSLock()
    private var value = PersistedClientState()
    public init() {}
    public func load() throws -> PersistedClientState {
        lock.lock()
        defer { lock.unlock() }
        return value
    }
    public func save(_ state: PersistedClientState) throws {
        lock.lock()
        defer { lock.unlock() }
        value = state
    }
    public func clear() throws {
        lock.lock()
        defer { lock.unlock() }
        value = PersistedClientState()
    }
}

public struct FileClientStateStore: ClientStateStore {
    public let fileURL: URL
    private let lock = NSLock()

    public init(
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default",
        directory: URL? = nil
    ) throws {
        let base =
            directory
            ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
        fileURL = folder.appendingPathComponent("state.json")
    }

    public func load() throws -> PersistedClientState {
        lock.lock()
        defer { lock.unlock() }
        guard let data = try FileSecretStore.readExistingFile(fileURL) else { return PersistedClientState() }
        return try JSONDecoder().decode(PersistedClientState.self, from: data)
    }

    public func save(_ state: PersistedClientState) throws {
        lock.lock()
        defer { lock.unlock() }
        let data = try JSONEncoder().encode(state)
        try AtomicFileWriter.write(data, to: fileURL)
        try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: fileURL.path)
    }

    public func clear() throws {
        lock.lock()
        defer { lock.unlock() }
        try? FileManager.default.removeItem(at: fileURL)
    }
}

public enum StorageProfile {
    public static func component(_ profile: String) -> String {
        let clean = String(profile.map { $0.isASCII && ($0.isLetter || $0.isNumber || "-_.".contains($0)) ? $0 : "_" })
        guard !clean.isEmpty else { return "default" }
        if clean == profile, clean != ".", clean != "..", clean.count <= 80 { return clean }
        let hash = SHA256.hash(data: Data(profile.utf8)).prefix(8).map { String(format: "%02x", $0) }.joined()
        return "\(clean.prefix(60))-\(hash)"
    }
}

public enum StorageError: Swift.Error { case secureRandomUnavailable }

public protocol EventLog: Sendable {
    func record(_ event: String, id: String?)
    func export() throws -> Data
    func erase() throws
}

extension EventLog {
    public func erase() throws {}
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
    private let events: Set<String> = [
        "connect", "ready", "disconnect", "error", "pair_start", "pair_join", "pair_step", "pair_done", "pair_failed",
        "unlink", "message_sent", "message_acked", "message_received",
    ]

    public init(
        profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default", directory: URL? = nil
    ) throws {
        let base =
            directory
            ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        fileURL = folder.appendingPathComponent("events.log")
    }

    public func record(_ event: String, id: String? = nil) {
        guard events.contains(event) else { return }
        let safeID = id.flatMap { UUID(uuidString: $0)?.uuidString.lowercased() }
        let stamp = ISO8601DateFormatter().string(from: Date())
        let line = "\(stamp) \(event)\(safeID.map { " id=\($0)" } ?? "")\n"
        lock.lock()
        defer { lock.unlock() }
        var data = (try? Data(contentsOf: fileURL)) ?? Data()
        data.append(Data(line.utf8))
        if data.count > cap {
            let start = data.count - cap
            if let newline = data[start...].firstIndex(of: 10) {
                data = Data(data[(newline + 1)...])
            } else {
                data = Data(data.suffix(cap))
            }
        }
        try? AtomicFileWriter.write(data, to: fileURL)
    }

    public func export() throws -> Data {
        lock.lock()
        defer { lock.unlock() }
        return (try? Data(contentsOf: fileURL)) ?? Data()
    }

    public func erase() throws {
        lock.lock()
        defer { lock.unlock() }
        for name in ["events.log", "events.log.1", ".events.log.tmp"] {
            let url = fileURL.deletingLastPathComponent().appendingPathComponent(name)
            if FileManager.default.fileExists(atPath: url.path) { try FileManager.default.removeItem(at: url) }
        }
    }
}

private enum AtomicFileWriter {
    static func write(_ data: Data, to url: URL) throws {
        let temporary = url.deletingLastPathComponent()
            .appendingPathComponent(".\(url.lastPathComponent).tmp")
        let fm = FileManager.default
        if fm.fileExists(atPath: temporary.path) { try fm.removeItem(at: temporary) }
        try data.write(to: temporary)
        try fm.setAttributes([.posixPermissions: 0o600], ofItemAtPath: temporary.path)
        let status = temporary.path.withCString { source in
            url.path.withCString { destination in Darwin.rename(source, destination) }
        }
        guard status == 0 else { throw POSIXError(POSIXErrorCode(rawValue: errno) ?? .EIO) }
    }
}
