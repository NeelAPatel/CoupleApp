import CryptoKit
import Foundation

public enum CoupleCrypto {
    public static let emojis = [
        "🐶", "🐱", "🐭", "🐰", "🐻", "🐼", "🐸", "🐵", "🐔", "🐧", "🦆", "🦉", "🐴", "🦄", "🐝", "🦋", "🐌", "🐢", "🐍", "🐙", "🐠", "🐳",
        "🐘", "🦒", "🌵", "🌲", "🌴", "🍁", "🍄", "🌻", "🌹", "🌙", "⭐", "🔥", "🌈", "⛄", "🍎", "🍌", "🍉", "🍇", "🍓", "🍒", "🍍", "🥕",
        "🌽", "🍕", "🍔", "🍩", "🎂", "🍭", "⚽", "🏀", "🎸", "🎺", "🎲", "🎯", "🚗", "🚲", "🚀", "⛵", "🏠", "🔑", "🎈", "🎁",
    ]
    public static let info = Data("couple-msg-v1".utf8)
    public static let profileInfo = Data("couple-profile-v1".utf8)
    public static func valid(_ text: String) -> Bool { (1...150).contains(text.count) && text.utf8.count <= 2000 }
    public static func commitment(_ publicKey: Data) -> Data { Data(SHA256.hash(data: publicKey)) }
    public static func check(_ a: Data, _ b: Data) -> Data {
        Data(SHA256.hash(data: Data("couple-check-v1".utf8) + a + b))
    }
    public static func pairingEmojis(a: Data, b: Data) -> [String] {
        let digest = check(a, b)
        return (0..<4).map { emojis[Int(digest[$0] & 63)] }
    }
    public static func key(privateKey: P256.KeyAgreement.PrivateKey, partner: Data, a: Data, b: Data) throws
        -> SymmetricKey
    {
        let publicKey = try P256.KeyAgreement.PublicKey(x963Representation: partner)
        let shared = try privateKey.sharedSecretFromKeyAgreement(with: publicKey)
        return shared.hkdfDerivedSymmetricKey(
            using: SHA256.self, salt: Data(SHA256.hash(data: a + b)), sharedInfo: info, outputByteCount: 32)
    }
    public static func aad(sender: Data, id: String) -> Data { info + sender + Data(id.utf8) }
    public static func profileAAD(sender: Data) -> Data { profileInfo + sender }
    public static func seal(_ plaintext: Data, key: SymmetricKey, sender: Data, id: String, nonce: AES.GCM.Nonce? = nil)
        throws -> Data
    {
        try AES.GCM.seal(plaintext, using: key, nonce: nonce, authenticating: aad(sender: sender, id: id)).combined!
    }
    public static func open(_ box: Data, key: SymmetricKey, sender: Data, id: String) throws -> Data {
        try AES.GCM.open(AES.GCM.SealedBox(combined: box), using: key, authenticating: aad(sender: sender, id: id))
    }
}
