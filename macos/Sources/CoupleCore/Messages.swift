import Foundation
import CryptoKit

public struct MessageContent: Codable, Equatable, Sendable {
    public let text: String
    public let sentAt: Int64

    /// The sender's own avatar, if they picked one.
    public let avatar: String?

    public init(text: String, sentAt: Int64, avatar: String? = nil) {
        self.text = text
        self.sentAt = sentAt
        self.avatar = avatar
    }

    private enum CodingKeys: String, CodingKey { case text, sentAt, avatar }

    /// A bad avatar is ignored; it never costs the message.
    public init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        let avatar = try? values.decodeIfPresent(String.self, forKey: .avatar)
        self.init(text: try values.decode(String.self, forKey: .text),
                  sentAt: try values.decode(Int64.self, forKey: .sentAt),
                  avatar: avatar.flatMap { $0 }.flatMap { Self.validAvatar($0) ? $0 : nil })
    }

    /// Exactly one grapheme cluster of 1 to 64 UTF-8 bytes.
    public static func validAvatar(_ value: String) -> Bool {
        value.count == 1 && value.utf8.count <= 64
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
