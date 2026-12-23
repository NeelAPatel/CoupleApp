import Foundation
import CryptoKit

public struct MessageContent: Codable, Equatable, Sendable {
    public let text: String
    public let sentAt: Int64

    public init(text: String, sentAt: Int64) {
        self.text = text
        self.sentAt = sentAt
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
