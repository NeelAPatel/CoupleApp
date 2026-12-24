import CryptoKit
import Foundation

public enum AppStorageIdentity {
    #if LITTLEHEARTS_RELEASE
    public static let supportFolderName = "io.github.neelapatel.littlehearts"
    public static let isRelease = true
    #else
    public static let supportFolderName = "io.github.neelapatel.littlehearts-test"
    public static let isRelease = false
    #endif
}

public protocol SecretStore: Sendable {
    func data(forKey key: String) throws -> Data?
    func set(_ data: Data, forKey key: String) throws
    func remove(_ key: String) throws
}

public enum ClientSecretKey {
    public static let cancelToken = "cancel-token"
}

public final class MemorySecretStore: SecretStore, @unchecked Sendable {
    private let lock = NSLock()
    private var values: [String: Data] = [:]

    public init() {}
    public func data(forKey key: String) throws -> Data? { lock.lock(); defer { lock.unlock() }; return values[key] }
    public func set(_ data: Data, forKey key: String) throws { lock.lock(); defer { lock.unlock() }; values[key] = data }
    public func remove(_ key: String) throws { lock.lock(); defer { lock.unlock() }; values.removeValue(forKey: key) }
}

public final class FileSecretStore: SecretStore, @unchecked Sendable {
    public let fileURL: URL
    private static let lock = NSLock()

    public init(profile: String = ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default",
                directory: URL? = nil) throws {
        let base = directory ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
        let folder = base.appendingPathComponent(StorageProfile.component(profile), isDirectory: true)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: folder.path)
        fileURL = folder.appendingPathComponent("secrets.json")
        if FileManager.default.fileExists(atPath: fileURL.path) {
            try Self.protect(fileURL)
        }
    }

    public func data(forKey key: String) throws -> Data? {
        Self.lock.lock(); defer { Self.lock.unlock() }
        return try readValues()[key]
    }

    public func set(_ data: Data, forKey key: String) throws {
        Self.lock.lock(); defer { Self.lock.unlock() }
        var values = try readValues()
        values[key] = data
        try writeValues(values)
    }

    public func remove(_ key: String) throws {
        Self.lock.lock(); defer { Self.lock.unlock() }
        var values = try readValues()
        values.removeValue(forKey: key)
        try writeValues(values)
    }

    private func readValues() throws -> [String: Data] {
        do {
            return try JSONDecoder().decode([String: Data].self, from: Data(contentsOf: fileURL))
        } catch let error as CocoaError where error.code == .fileReadNoSuchFile {
            return [:]
        }
    }

    private func writeValues(_ values: [String: Data]) throws {
        let data = try JSONEncoder().encode(values)
        try data.write(to: fileURL, options: .atomic)
        try Self.protect(fileURL)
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
public enum AppTheme: String, Codable, CaseIterable, Sendable { case system = "System", light = "Light", dark = "Dark" }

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

    public init(message: MessageContent? = nil, messageID: String? = nil, messageWatermark: Int64? = nil,
                messageReceivedAt: Int64? = nil, partnerProfileAt: Int64? = nil, pending: PendingMessage? = nil,
                lastSentMessage: MessageContent? = nil, lastSentID: String? = nil, lastSentStatus: SendStatus? = nil,
                shownIDs: [String] = [], avatar: String? = nil, partnerName: String = "Partner",
                partnerNameComplete: Bool = false, theme: AppTheme = .system, autoClearHours: Int = 0,
                recentEmoji: [String] = [], unlinkPending: Bool = false, supportId: String? = nil, ownAvatar: String? = nil,
                ownName: String? = nil, partnerNameOverride: String? = nil, partnerAvatarOverride: String? = nil,
                partnerSentName: String? = nil) {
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
        let cleanOverride = partnerNameOverride.flatMap(MessageContent.normalizedName).flatMap { $0 == "Partner" ? nil : $0 }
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
        self.init(message: try values.decodeIfPresent(MessageContent.self, forKey: .message),
                  messageID: try values.decodeIfPresent(String.self, forKey: .messageID),
                  messageWatermark: try values.decodeIfPresent(Int64.self, forKey: .messageWatermark),
                  messageReceivedAt: try values.decodeIfPresent(Int64.self, forKey: .messageReceivedAt),
                  partnerProfileAt: try values.decodeIfPresent(Int64.self, forKey: .partnerProfileAt),
                  pending: try values.decodeIfPresent(PendingMessage.self, forKey: .pending),
                  lastSentMessage: try values.decodeIfPresent(MessageContent.self, forKey: .lastSentMessage),
                  lastSentID: try values.decodeIfPresent(String.self, forKey: .lastSentID),
                  lastSentStatus: try values.decodeIfPresent(SendStatus.self, forKey: .lastSentStatus),
                  shownIDs: try values.decodeIfPresent([String].self, forKey: .shownIDs) ?? [],
                  avatar: values.contains(.partnerSentAvatar)
                    ? try values.decodeIfPresent(String.self, forKey: .partnerSentAvatar)
                    : Self.cleanLegacyAvatar(try values.decodeIfPresent(String.self, forKey: .avatar)),
                  partnerName: try values.decodeIfPresent(String.self, forKey: .partnerName) ?? "Partner",
                  partnerNameComplete: try values.decodeIfPresent(Bool.self, forKey: .partnerNameComplete) ?? false,
                  theme: try values.decodeIfPresent(AppTheme.self, forKey: .theme) ?? .system,
                  autoClearHours: try values.decodeIfPresent(Int.self, forKey: .autoClearHours) ?? 0,
                  recentEmoji: try values.decodeIfPresent([String].self, forKey: .recentEmoji) ?? [],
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
        let base = directory ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName, isDirectory: true)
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
        guard !clean.isEmpty else { return "default" }
        if clean == profile, clean.count <= 80 { return clean }
        let hash = SHA256.hash(data: Data(profile.utf8)).prefix(8).map { String(format: "%02x", $0) }.joined()
        return "\(clean.prefix(60))-\(hash)"
    }
}

public enum StorageError: Swift.Error { case secureRandomUnavailable }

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
        let base = directory ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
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
