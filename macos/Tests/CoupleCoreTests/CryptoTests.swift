import CryptoKit
import XCTest

@testable import LittleHeartsCore

final class CryptoTests: XCTestCase {
    func testFreshNoncesForMessageAndProfile() throws {
        let key = SymmetricKey(size: .bits256)
        let sender = Data(repeating: 1, count: 65)
        let first = try CoupleCrypto.seal(Data("hello".utf8), key: key, sender: sender, id: "id")
        let second = try CoupleCrypto.seal(Data("hello".utf8), key: key, sender: sender, id: "id")
        XCTAssertNotEqual(first.prefix(12), second.prefix(12), "Message sealing must use a fresh nonce")
        let profile = ProfileContent(sentAt: 1, avatar: "🐱", name: "Alice")
        let a = try XCTUnwrap(Data(base64Encoded: Profiles.seal(profile, key: key, sender: sender)))
        let b = try XCTUnwrap(Data(base64Encoded: Profiles.seal(profile, key: key, sender: sender)))
        XCTAssertNotEqual(a.prefix(12), b.prefix(12), "Profile sealing must use a fresh nonce")
    }

    func testProfileVector() throws {
        let url = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent("shared/testvectors.json")
        let all = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any])
        let vector = try XCTUnwrap(all["profile"] as? [String: String])
        let key = SymmetricKey(data: Data(base64Encoded: try XCTUnwrap(all["key"] as? String))!)
        let sender = Data(base64Encoded: try XCTUnwrap(all["pubA"] as? String))!
        let nonce = try AES.GCM.Nonce(data: Data(base64Encoded: try XCTUnwrap(vector["nonce"]))!)
        let content = ProfileContent(sentAt: 1_700_000_000_002, avatar: "🐱", name: "Alice")
        XCTAssertEqual(CoupleCrypto.profileAAD(sender: sender), Data(base64Encoded: try XCTUnwrap(vector["aad"]))!)
        let box = try Profiles.seal(content, key: key, sender: sender, nonce: nonce)
        XCTAssertEqual(box, vector["box"])
        let expectedBox = try AES.GCM.SealedBox(combined: Data(base64Encoded: try XCTUnwrap(vector["box"]))!)
        let expectedPlaintext = try AES.GCM.open(
            expectedBox, using: key, authenticating: CoupleCrypto.profileAAD(sender: sender))
        XCTAssertEqual(String(decoding: expectedPlaintext, as: UTF8.self), vector["plaintext"])
        XCTAssertEqual(try Profiles.open(try XCTUnwrap(vector["box"]), key: key, sender: sender), content)
    }

    func testEmptyAvatarRoundTrip() throws {
        let message = MessageContent(text: "hello", sentAt: 1, avatar: "")
        let data = try JSONEncoder().encode(message)
        XCTAssertEqual(try JSONDecoder().decode(MessageContent.self, from: data).avatar, "")
    }

    func testVectors() throws {
        let url = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent("shared/testvectors.json")
        let v = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any])
        func data(_ name: String) -> Data { Data(base64Encoded: v[name] as! String)! }
        let a = data("pubA")
        let b = data("pubB")
        let priv = try P256.KeyAgreement.PrivateKey(rawRepresentation: data("privateA"))
        XCTAssertEqual(priv.publicKey.x963Representation, a)
        let privB = try P256.KeyAgreement.PrivateKey(rawRepresentation: data("privateB"))
        XCTAssertEqual(privB.publicKey.x963Representation, b)
        XCTAssertEqual(CoupleCrypto.commitment(a), data("commitment"))
        XCTAssertEqual(CoupleCrypto.check(a, b), data("check"))
        let shared = try priv.sharedSecretFromKeyAgreement(with: P256.KeyAgreement.PublicKey(x963Representation: b))
        XCTAssertEqual(shared.withUnsafeBytes { Data($0) }, data("shared"))
        XCTAssertEqual(Data(SHA256.hash(data: a + b)), data("salt"))
        XCTAssertEqual(CoupleCrypto.emojis.count, 64)
        XCTAssertEqual(CoupleCrypto.pairingEmojis(a: a, b: b), v["chosenEmoji"] as! [String])
        let key = try CoupleCrypto.key(privateKey: priv, partner: b, a: a, b: b)
        XCTAssertEqual(key.withUnsafeBytes { Data($0) }, data("key"))
        let id = v["id"] as! String
        XCTAssertEqual(CoupleCrypto.aad(sender: a, id: id), data("aad"))
        let plain = Data((v["plaintext"] as! String).utf8)
        XCTAssertEqual(
            try CoupleCrypto.seal(plain, key: key, sender: a, id: id, nonce: AES.GCM.Nonce(data: data("nonce"))),
            data("box"))
        XCTAssertEqual(try CoupleCrypto.open(data("box"), key: key, sender: a, id: id), plain)
        XCTAssertThrowsError(try CoupleCrypto.open(data("tamperedBox"), key: key, sender: a, id: id))
        let empty = try XCTUnwrap(v["emptyAvatarMessage"] as? [String: String])
        let emptyPlain = try CoupleCrypto.open(
            try XCTUnwrap(Data(base64Encoded: try XCTUnwrap(empty["box"]))), key: key, sender: a,
            id: try XCTUnwrap(empty["id"]))
        XCTAssertEqual(String(decoding: emptyPlain, as: UTF8.self), empty["plaintext"])
        XCTAssertEqual(try JSONDecoder().decode(MessageContent.self, from: emptyPlain).avatar, "")
        for item in v["textLimits"] as! [[String: Any]] {
            XCTAssertEqual(CoupleCrypto.valid(item["text"] as! String), item["valid"] as! Bool)
        }
    }
}

final class FrameTests: XCTestCase {
    func testFrameRoundTripAndUnknownFields() throws {
        let encoded = try FrameCodec.encode(
            type: "ready", fields: ["partnerOnline": true, "future": "ignored by client"])
        let decoded = try FrameCodec.decode(encoded)
        XCTAssertEqual(decoded.type, "ready")
        XCTAssertEqual(decoded.bool("partnerOnline"), true)
        XCTAssertEqual(decoded["future"], "ignored by client")
        XCTAssertThrowsError(try FrameCodec.decode("[]"))
        XCTAssertThrowsError(try FrameCodec.decode("{}"))
    }

    func testAvatarVectors() throws {
        let url = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent("shared/testvectors.json")
        let all = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any])
        for rule in try XCTUnwrap(all["avatarRules"] as? [[String: Any]]) {
            XCTAssertEqual(MessageContent.validAvatar(rule["avatar"] as! String), rule["valid"] as! Bool, "\(rule)")
        }
        let message = try XCTUnwrap(all["avatarMessage"] as? [String: Any])
        let plaintext = try XCTUnwrap(message["plaintext"] as? String)
        XCTAssertEqual(try JSONDecoder().decode(MessageContent.self, from: Data(plaintext.utf8)).avatar, "🐱")
        for bad in [
            #"{"text":"a","sentAt":1,"avatar":5}"#, #"{"text":"a","sentAt":1,"avatar":"ab"}"#,
            #"{"text":"a","sentAt":1}"#,
        ] {
            let content = try JSONDecoder().decode(MessageContent.self, from: Data(bad.utf8))
            XCTAssertEqual(content.text, "a")
            XCTAssertNil(content.avatar)
        }
    }

    func testSenderNameVectorsIgnoreInvalidNamesWithoutDroppingMessages() throws {
        let url = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
            .deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent("shared/testvectors.json")
        let all = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any])
        for rule in try XCTUnwrap(all["nameRules"] as? [[String: Any]]) {
            let rawName = rule["name"]
            let expected = rule["valid"] as! Bool ? (rule["normalized"] as? String) : nil
            if let string = rawName as? String {
                XCTAssertEqual(MessageContent.normalizedName(string), expected, "\(rule)")
            } else {
                XCTAssertNil(expected)
            }
            var object: [String: Any] = ["text": "kept", "sentAt": 1]
            object["name"] = rawName
            let data = try JSONSerialization.data(withJSONObject: object)
            let message = try JSONDecoder().decode(MessageContent.self, from: data)
            XCTAssertEqual(message.text, "kept", "Invalid sender name must not drop the message: \(rule)")
            XCTAssertEqual(message.name, expected, "\(rule)")
        }

        let missing = try JSONDecoder().decode(MessageContent.self, from: Data(#"{"text":"kept","sentAt":1}"#.utf8))
        XCTAssertEqual(missing.text, "kept")
        XCTAssertNil(missing.name)
    }
}
