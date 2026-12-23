using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace LittleHearts.Core;

public record MessageContent(string Text, long SentAt);
public record KeyMaterial(string PrivateKey, string PublicKey);

public static class Crypto
{
    public static readonly string[] Emoji = ["🐶","🐱","🐭","🐰","🐻","🐼","🐸","🐵","🐔","🐧","🦆","🦉","🐴","🦄","🐝","🦋","🐌","🐢","🐍","🐙","🐠","🐳","🐘","🦒","🌵","🌲","🌴","🍁","🍄","🌻","🌹","🌙","⭐","🔥","🌈","⛄","🍎","🍌","🍉","🍇","🍓","🍒","🍍","🥕","🌽","🍕","🍔","🍩","🎂","🍭","⚽","🏀","🎸","🎺","🎲","🎯","🚗","🚲","🚀","⛵","🏠","🔑","🎈","🎁"];
    private static readonly byte[] Info = Encoding.UTF8.GetBytes("couple-msg-v1");
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static KeyMaterial GenerateKeys() { using var e = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256); var p = e.ExportParameters(true); return new(Convert.ToBase64String(p.D!), Convert.ToBase64String(Point(p.Q))); }
    public static string Token() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private static byte[] Point(ECPoint p) => [4, .. p.X!, .. p.Y!];
    private static ECPoint ParsePoint(byte[] p) { if (p.Length != 65 || p[0] != 4) throw new CryptographicException("Invalid public key"); return new() { X = p[1..33], Y = p[33..65] }; }
    public static byte[] Commitment(byte[] pub) => SHA256.HashData(pub);
    public static byte[] Shared(byte[] privateKey, byte[] ownPublic, byte[] partnerPublic) { using var own = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = privateKey, Q = ParsePoint(ownPublic) }); using var partner = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = ParsePoint(partnerPublic) }); return own.DeriveRawSecretAgreement(partner.PublicKey); }
    public static byte[] Salt(byte[] a, byte[] b) => SHA256.HashData([.. a, .. b]);
    public static byte[] Key(byte[] shared, byte[] a, byte[] b) => HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, Salt(a,b), Info);
    public static byte[] Check(byte[] a, byte[] b) => SHA256.HashData([.. Encoding.UTF8.GetBytes("couple-check-v1"), .. a, .. b]);
    public static string[] CheckEmoji(byte[] a, byte[] b) => Check(a,b).Take(4).Select(x => Emoji[x & 63]).ToArray();
    public static byte[] Aad(byte[] sender, string id) => [.. Info, .. sender, .. Encoding.UTF8.GetBytes(id)];
    public static string Plaintext(MessageContent content)
    {
        var text = new StringBuilder();
        foreach (var c in content.Text)
        {
            switch (c)
            {
                case '\"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default: if (c < 32) text.Append($"\\u{(int)c:x4}"); else text.Append(c); break;
            }
        }
        return "{\"text\":\"" + text + "\",\"sentAt\":" + content.SentAt.ToString(CultureInfo.InvariantCulture) + "}";
    }
    public static string Seal(byte[] key, byte[] sender, string id, MessageContent content, byte[]? nonce = null) { if (!TextLimits.IsValid(content.Text)) throw new ArgumentException("Invalid message text"); nonce ??= RandomNumberGenerator.GetBytes(12); if (nonce.Length != 12) throw new ArgumentException("Invalid nonce"); var plain = Encoding.UTF8.GetBytes(Plaintext(content)); var cipher = new byte[plain.Length]; var tag = new byte[16]; using var aes = new AesGcm(key, 16); aes.Encrypt(nonce, plain, cipher, tag, Aad(sender,id)); return Convert.ToBase64String([.. nonce, .. cipher, .. tag]); }
    public static MessageContent Open(byte[] key, byte[] sender, string id, string box) { var data = Convert.FromBase64String(box); if (data.Length < 28) throw new CryptographicException("Invalid box"); var plain = new byte[data.Length-28]; using var aes = new AesGcm(key,16); aes.Decrypt(data.AsSpan(0,12), data.AsSpan(12,plain.Length), data.AsSpan(data.Length-16), plain, Aad(sender,id)); var result = JsonSerializer.Deserialize<MessageContent>(plain, Json) ?? throw new JsonException(); if (result.Text is null || !TextLimits.IsValid(result.Text)) throw new JsonException("Invalid text"); return result; }
}
