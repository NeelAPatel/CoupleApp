using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LittleHearts.Core;

public record MessageContent(string Text, long SentAt, string? Avatar = null, string? Name = null);
public record ProfileContent(long SentAt, string? Avatar = null, string? Name = null);
public record KeyMaterial(string PrivateKey, string PublicKey);

public static class Crypto
{
    public static readonly string[] Emoji = ["🐶", "🐱", "🐭", "🐰", "🐻", "🐼", "🐸", "🐵", "🐔", "🐧", "🦆", "🦉", "🐴", "🦄", "🐝", "🦋", "🐌", "🐢", "🐍", "🐙", "🐠", "🐳", "🐘", "🦒", "🌵", "🌲", "🌴", "🍁", "🍄", "🌻", "🌹", "🌙", "⭐", "🔥", "🌈", "⛄", "🍎", "🍌", "🍉", "🍇", "🍓", "🍒", "🍍", "🥕", "🌽", "🍕", "🍔", "🍩", "🎂", "🍭", "⚽", "🏀", "🎸", "🎺", "🎲", "🎯", "🚗", "🚲", "🚀", "⛵", "🏠", "🔑", "🎈", "🎁"];
    private static readonly byte[] Info = Encoding.UTF8.GetBytes("couple-msg-v1");
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    public static KeyMaterial GenerateKeys()
    {
        using var e = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var p = e.ExportParameters(true);
        return new(Convert.ToBase64String(p.D!), Convert.ToBase64String(Point(p.Q)));
    }
    public static string Token() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private static byte[] Point(ECPoint p) => [4, .. p.X!, .. p.Y!];
    private static ECPoint ParsePoint(byte[] p)
    {
        if (p.Length != 65 || p[0] != 4)
            throw new CryptographicException("Invalid public key");
        return new()
        {
            X = p[1..33],
            Y = p[33..65]
        };
    }
    public static byte[] Commitment(byte[] pub) => SHA256.HashData(pub);
    public static byte[] Shared(byte[] privateKey, byte[] ownPublic, byte[] partnerPublic)
    {
        using var own = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = privateKey, Q = ParsePoint(ownPublic) });
        using var partner = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = ParsePoint(partnerPublic) });
        return own.DeriveRawSecretAgreement(partner.PublicKey);
    }
    public static byte[] Salt(byte[] a, byte[] b) => SHA256.HashData([.. a, .. b]);
    public static byte[] Key(byte[] shared, byte[] a, byte[] b) => HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, Salt(a, b), Info);
    public static byte[] Check(byte[] a, byte[] b) => SHA256.HashData([.. Encoding.UTF8.GetBytes("couple-check-v1"), .. a, .. b]);
    public static string[] CheckEmoji(byte[] a, byte[] b) => Check(a, b).Take(4).Select(x => Emoji[x & 63]).ToArray();
    public static byte[] Aad(byte[] sender, string id) => [.. Info, .. sender, .. Encoding.UTF8.GetBytes(id)];
    public static bool IsValidAvatar(string? avatar)
    {
        if (string.IsNullOrEmpty(avatar))
            return false;
        try
        {
            return StrictUtf8.GetByteCount(avatar) is >= 1 and <= 64 && new StringInfo(avatar).LengthInTextElements == 1;
        }
        catch (EncoderFallbackException) { return false; }
    }
    public static string? NormalizeName(string? name)
    {
        if (name is null || name.Any(char.IsControl))
            return null;
        name = name.Trim();
        return IsNameLengthValid(name) && new StringInfo(name).LengthInTextElements >= 1 ? name : null;
    }
    public static bool NameWithinLimits(string? name)
    {
        if (name is null || name.Any(char.IsControl))
            return false;
        return IsNameLengthValid(name);
    }
    private static bool IsNameLengthValid(string name)
    {
        try
        {
            return StrictUtf8.GetByteCount(name) <= 200 && new StringInfo(name).LengthInTextElements <= 24;
        }
        catch (EncoderFallbackException) { return false; }
    }
    private static string Escape(string value)
    {
        var escaped = new StringBuilder();
        foreach (var c in value)
        {
            switch (c)
            {
                case '\"':
                    escaped.Append("\\\"");
                    break;
                case '\\':
                    escaped.Append("\\\\");
                    break;
                case '\b':
                    escaped.Append("\\b");
                    break;
                case '\f':
                    escaped.Append("\\f");
                    break;
                case '\n':
                    escaped.Append("\\n");
                    break;
                case '\r':
                    escaped.Append("\\r");
                    break;
                case '\t':
                    escaped.Append("\\t");
                    break;
                default:
                    if (c < 32)
                        escaped.Append($"\\u{(int)c:x4}");
                    else
                        escaped.Append(c);
                    break;
            }
        }
        return escaped.ToString();
    }
    public static string Plaintext(MessageContent content)
    {
        var json = "{\"text\":\"" + Escape(content.Text) + "\",\"sentAt\":" + content.SentAt.ToString(CultureInfo.InvariantCulture);
        if (content.Avatar is not null)
            json += ",\"avatar\":\"" + Escape(content.Avatar) + "\"";
        if (content.Name is not null)
            json += ",\"name\":\"" + Escape(content.Name) + "\"";
        return json + "}";
    }
    public static string Seal(byte[] key, byte[] sender, string id, MessageContent content, byte[]? nonce = null)
    {
        if (!TextLimits.IsValid(content.Text))
            throw new ArgumentException("Invalid message text");
        if (content.Avatar is not null && content.Avatar != "" && !IsValidAvatar(content.Avatar))
            throw new ArgumentException("Invalid avatar");
        if (content.Name is not null)
            content = content with
            {
                Name = NormalizeName(content.Name) ?? throw new ArgumentException("Invalid name")
            };
        nonce ??= RandomNumberGenerator.GetBytes(12);
        if (nonce.Length != 12)
            throw new ArgumentException("Invalid nonce");
        var plain = Encoding.UTF8.GetBytes(Plaintext(content));
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, cipher, tag, Aad(sender, id));
        return Convert.ToBase64String([.. nonce, .. cipher, .. tag]);
    }
    public static MessageContent Open(byte[] key, byte[] sender, string id, string box)
    {
        var data = Convert.FromBase64String(box);
        if (data.Length < 28)
            throw new CryptographicException("Invalid box");
        var plain = new byte[data.Length - 28];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(data.AsSpan(0, 12), data.AsSpan(12, plain.Length), data.AsSpan(data.Length - 16), plain, Aad(sender, id));
        using var document = JsonDocument.Parse(plain);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("text", out var textValue) || textValue.ValueKind != JsonValueKind.String || !root.TryGetProperty("sentAt", out var sentAtValue) || !sentAtValue.TryGetInt64(out var sentAt))
            throw new JsonException("Invalid message");
        var text = textValue.GetString()!;
        if (!TextLimits.IsValid(text))
            throw new JsonException("Invalid text");
        string? avatar = null;
        if (root.TryGetProperty("avatar", out var avatarValue) && avatarValue.ValueKind == JsonValueKind.String)
        {
            var candidate = avatarValue.GetString();
            if (candidate == "" || IsValidAvatar(candidate))
                avatar = candidate;
        }
        string? name = null;
        if (root.TryGetProperty("name", out var nameValue) && nameValue.ValueKind == JsonValueKind.String)
            name = NormalizeName(nameValue.GetString());
        return new(text, sentAt, avatar, name);
    }
    public static string SealProfile(byte[] key, byte[] sender, ProfileContent content, byte[]? nonce = null)
    {
        if (content.Avatar is not null && content.Avatar != "" && !IsValidAvatar(content.Avatar))
            throw new ArgumentException("Invalid avatar");
        if (content.Name is not null)
            content = content with
            {
                Name = NormalizeName(content.Name) ?? throw new ArgumentException("Invalid name")
            };
        nonce ??= RandomNumberGenerator.GetBytes(12);
        if (nonce.Length != 12)
            throw new ArgumentException("Invalid nonce");
        var json = "{\"sentAt\":" + content.SentAt.ToString(CultureInfo.InvariantCulture);
        if (content.Avatar is not null)
            json += ",\"avatar\":\"" + Escape(content.Avatar) + "\"";
        if (content.Name is not null)
            json += ",\"name\":\"" + Escape(content.Name) + "\"";
        var plain = Encoding.UTF8.GetBytes(json + "}");
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, cipher, tag, (byte[])[.. Encoding.UTF8.GetBytes("couple-profile-v1"), .. sender]);
        return Convert.ToBase64String([.. nonce, .. cipher, .. tag]);
    }
    public static ProfileContent OpenProfile(byte[] key, byte[] sender, string box)
    {
        var bytes = Convert.FromBase64String(box);
        if (bytes.Length < 28)
            throw new CryptographicException("Invalid box");
        var plain = new byte[bytes.Length - 28];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(12, plain.Length), bytes.AsSpan(bytes.Length - 16), plain, [.. Encoding.UTF8.GetBytes("couple-profile-v1"), .. sender]);
        using var doc = JsonDocument.Parse(plain);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("sentAt", out var time) || time.ValueKind != JsonValueKind.Number || !time.TryGetInt64(out var sentAt))
            throw new JsonException("Invalid profile");
        string? avatar = null, name = null;
        if (root.TryGetProperty("avatar", out var a) && a.ValueKind == JsonValueKind.String)
        {
            var value = a.GetString();
            if (value == "" || IsValidAvatar(value))
                avatar = value;
        }
        if (root.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String)
            name = NormalizeName(n.GetString());
        return new(sentAt, avatar, name);
    }

}

