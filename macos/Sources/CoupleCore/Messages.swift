import Foundation
import CryptoKit

public struct MessageContent: Codable, Equatable, Sendable {
    public let text: String
    public let sentAt: Int64

    /// The sender's own avatar, if they picked one.
    public let avatar: String?
    /// The sender's own name, if they picked one.
    public let name: String?

    public init(text: String, sentAt: Int64, avatar: String? = nil, name: String? = nil) {
        self.text = text
        self.sentAt = sentAt
        self.avatar = avatar
        self.name = name.flatMap(Self.normalizedName)
    }

    private enum CodingKeys: String, CodingKey { case text, sentAt, avatar, name }

    /// A bad avatar is ignored; it never costs the message.
    public init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        let avatar = try? values.decodeIfPresent(String.self, forKey: .avatar)
        let name = try? values.decodeIfPresent(String.self, forKey: .name)
        self.init(text: try values.decode(String.self, forKey: .text),
                  sentAt: try values.decode(Int64.self, forKey: .sentAt),
                  avatar: avatar.flatMap { $0 }.flatMap { ($0.isEmpty || Self.validAvatar($0)) ? $0 : nil },
                  name: name.flatMap { $0 }.flatMap(Self.normalizedName))
    }

    /// Produces a protocol-valid default from the build label, else the account's first name.
    public static func defaultName(buildSuffix: String, fullName: String, userName: String) -> String {
        let prefix = " (worktree: "
        let raw: String
        if buildSuffix.hasPrefix(prefix), buildSuffix.hasSuffix(")") {
            raw = "Mac@" + buildSuffix.dropFirst(prefix.count).dropLast()
        } else {
            raw = fullName.split(whereSeparator: \.isWhitespace).first.map(String.init) ?? userName
        }
        let filtered = String(raw.unicodeScalars.filter { $0.properties.generalCategory != .control })
        var result = ""
        for character in filtered {
            let candidate = result + String(character)
            if candidate.count > 24 || candidate.utf8.count > 200 { break }
            result = candidate
        }
        return normalizedName(result) ?? "Mac"
    }

    /// Exactly one grapheme cluster of 1 to 64 UTF-8 bytes.
    public static func validAvatar(_ value: String) -> Bool {
        value.count == 1 && value.utf8.count <= 64
    }

    /// Trims surrounding whitespace and enforces the sender-name protocol rules.
    public static func normalizedName(_ value: String) -> String? {
        guard !value.unicodeScalars.contains(where: { $0.properties.generalCategory == .control }) else { return nil }
        let clean = value.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !clean.isEmpty, clean.count <= 24, clean.utf8.count <= 200 else { return nil }
        return clean
    }
}

public enum MessageError: Error {
    case invalidText
    case invalidBox
    case boxTooLarge
}

public enum Messages {
    public static func seal(_ message: MessageContent, key: SymmetricKey, sender: Data, id: String) throws -> String {
        guard CoupleCrypto.valid(message.text) else { throw MessageError.invalidText }
        let data = try JSONEncoder().encode(message)
        let box = try CoupleCrypto.seal(data, key: key, sender: sender, id: id).base64EncodedString()
        guard box.count <= 4096 else { throw MessageError.boxTooLarge }
        return box
    }

    public static func open(_ box: String, key: SymmetricKey, sender: Data, id: String) throws -> MessageContent {
        guard box.count <= 4096, let data = Data(base64Encoded: box) else { throw MessageError.invalidBox }
        let plaintext = try CoupleCrypto.open(data, key: key, sender: sender, id: id)
        let message = try JSONDecoder().decode(MessageContent.self, from: plaintext)
        guard CoupleCrypto.valid(message.text) else { throw MessageError.invalidText }
        return message
    }
}

public struct ProfileContent: Codable, Equatable, Sendable {
    public let sentAt: Int64
    /// The sender's own avatar. Empty clears a previously saved avatar.
    public let avatar: String?
    /// The sender's own name, when set.
    public let name: String?

    public init(sentAt: Int64, avatar: String? = nil, name: String? = nil) {
        self.sentAt = sentAt
        self.avatar = avatar.flatMap { ($0.isEmpty || MessageContent.validAvatar($0)) ? $0 : nil }
        self.name = name.flatMap(MessageContent.normalizedName)
    }

    private enum CodingKeys: String, CodingKey { case sentAt, avatar, name }

    public init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        let avatar = try? values.decodeIfPresent(String.self, forKey: .avatar)
        let name = try? values.decodeIfPresent(String.self, forKey: .name)
        self.init(sentAt: try values.decode(Int64.self, forKey: .sentAt),
                  avatar: avatar.flatMap { $0 }, name: name.flatMap { $0 })
    }
}

public enum Profiles {
    public static func seal(_ profile: ProfileContent, key: SymmetricKey, sender: Data,
                            nonce: AES.GCM.Nonce? = nil) throws -> String {
        var json = "{\"sentAt\":\(profile.sentAt)"
        if let avatar = profile.avatar { json += ",\"avatar\":\(try encodedString(avatar))" }
        if let name = profile.name { json += ",\"name\":\(try encodedString(name))" }
        let plaintext = Data((json + "}").utf8)
        let sealed = try AES.GCM.seal(plaintext, using: key, nonce: nonce,
                                      authenticating: CoupleCrypto.profileAAD(sender: sender))
        let box = sealed.combined!.base64EncodedString()
        guard box.count <= 4096 else { throw MessageError.boxTooLarge }
        return box
    }

    public static func open(_ box: String, key: SymmetricKey, sender: Data) throws -> ProfileContent {
        guard box.count <= 4096, let data = Data(base64Encoded: box) else { throw MessageError.invalidBox }
        let sealed = try AES.GCM.SealedBox(combined: data)
        let plaintext = try AES.GCM.open(sealed, using: key, authenticating: CoupleCrypto.profileAAD(sender: sender))
        return try JSONDecoder().decode(ProfileContent.self, from: plaintext)
    }

    private static func encodedString(_ value: String) throws -> String {
        String(decoding: try JSONEncoder().encode(value), as: UTF8.self)
    }
}
