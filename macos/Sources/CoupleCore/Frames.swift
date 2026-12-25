import CoreFoundation
import Foundation

public struct RelayFrame: Sendable {
    public let type: String
    public let fields: [String: String]

    public init(type: String, fields: [String: String] = [:]) {
        self.type = type
        self.fields = fields
    }

    public subscript(_ key: String) -> String? { fields[key] }

    public func bool(_ key: String) -> Bool? {
        guard let value = fields[key] else { return nil }
        if value == "true" { return true }
        if value == "false" { return false }
        return nil
    }
}

public enum FrameCodec {
    public enum Error: Swift.Error { case invalidJSON, missingType }

    public static func encode(type: String, fields: [String: Any] = [:]) throws -> String {
        var object = fields
        object["type"] = type
        guard JSONSerialization.isValidJSONObject(object),
            let data = try? JSONSerialization.data(withJSONObject: object, options: [.sortedKeys]),
            let text = String(data: data, encoding: .utf8)
        else { throw Error.invalidJSON }
        return text
    }

    public static func decode(_ text: String) throws -> RelayFrame {
        guard let data = text.data(using: .utf8),
            let object = try? JSONSerialization.jsonObject(with: data),
            let dictionary = object as? [String: Any]
        else { throw Error.invalidJSON }
        guard let type = dictionary["type"] as? String else { throw Error.missingType }
        var fields: [String: String] = [:]
        for (key, value) in dictionary where key != "type" {
            if let string = value as? String {
                fields[key] = string
            } else if let number = value as? NSNumber {
                if CFGetTypeID(number) == CFBooleanGetTypeID() {
                    fields[key] = number.boolValue ? "true" : "false"
                } else {
                    fields[key] = number.stringValue
                }
            }
        }
        return RelayFrame(type: type, fields: fields)
    }
}
