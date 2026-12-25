using System.Text;
using System.Text.Json;
using LittleHearts.Core;
using Xunit;

public class CryptoTests
{
    [Fact]
    public void ProfileVector()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../shared/testvectors.json"))));
        var root = doc.RootElement;
        var vector = root.GetProperty("profile");
        byte[] Decode(JsonElement item, string name) => Convert.FromBase64String(item.GetProperty(name).GetString()!);
        var key = Decode(root, "key");
        var sender = Decode(root, "pubA");
        var box = vector.GetProperty("box").GetString()!;
        var content = new ProfileContent(1700000000002, "🐱", "Alice");
        Assert.Equal(box, Crypto.SealProfile(key, sender, content, Decode(vector, "nonce")));
        Assert.Equal(content, Crypto.OpenProfile(key, sender, box));
    }

    private static JsonElement Vectors()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../shared/testvectors.json"))));
        return doc.RootElement.Clone();
    }

    [Fact]
    public void SharedVectorsMatch()
    {
        var v = Vectors();
        string S(string n) => v.GetProperty(n).GetString()!;
        byte[] B(string n) => Convert.FromBase64String(S(n));
        Assert.Equal(v.GetProperty("emoji").EnumerateArray().Select(e => e.GetString()), Crypto.Emoji);
        var a = B("pubA");
        var b = B("pubB");
        Assert.Equal(B("commitment"), Crypto.Commitment(a));
        var shared = Crypto.Shared(B("privateA"), a, b);
        Assert.Equal(B("shared"), shared);
        Assert.Equal(shared, Crypto.Shared(B("privateB"), b, a));
        Assert.Equal(B("salt"), Crypto.Salt(a, b));
        var key = Crypto.Key(shared, a, b);
        Assert.Equal(B("key"), key);
        Assert.Equal(B("check"), Crypto.Check(a, b));
        Assert.Equal(v.GetProperty("chosenEmoji").EnumerateArray().Select(e => e.GetString()), Crypto.CheckEmoji(a, b));
        Assert.Equal(B("aad"), Crypto.Aad(a, S("id")));
        var message = new MessageContent("Hello 👋", 1700000000000);
        Assert.Equal(S("plaintext"), Crypto.Plaintext(message));
        Assert.Equal(S("box"), Crypto.Seal(key, a, S("id"), message, B("nonce")));
        Assert.Equal(message, Crypto.Open(key, a, S("id"), S("box")));
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => Crypto.Open(key, a, S("id"), S("tamperedBox")));
    }

    [Fact]
    public void AvatarMessageVectorMatches()
    {
        var v = Vectors();
        var vector = v.GetProperty("avatarMessage");
        var key = Convert.FromBase64String(v.GetProperty("key").GetString()!);
        var sender = Convert.FromBase64String(v.GetProperty("pubA").GetString()!);
        var id = vector.GetProperty("id").GetString()!;
        var expected = new MessageContent("Hello 👋", 1700000000001, vector.GetProperty("avatar").GetString());
        var box = vector.GetProperty("box").GetString()!;
        var nonce = Convert.FromBase64String(box)[..12];

        Assert.Equal(vector.GetProperty("plaintext").GetString(), Crypto.Plaintext(expected));
        Assert.Equal(box, Crypto.Seal(key, sender, id, expected, nonce));
        Assert.Equal(expected, Crypto.Open(key, sender, id, box));
    }

    [Fact]
    public void EmptyAvatarVectorAndSealRoundTrip()
    {
        var v = Vectors();
        var vector = v.GetProperty("emptyAvatarMessage");
        var key = Convert.FromBase64String(v.GetProperty("key").GetString()!);
        var sender = Convert.FromBase64String(v.GetProperty("pubA").GetString()!);
        var id = vector.GetProperty("id").GetString()!;
        var box = vector.GetProperty("box").GetString()!;
        var opened = Crypto.Open(key, sender, id, box);
        Assert.Equal("", opened.Avatar);
        Assert.Equal(vector.GetProperty("plaintext").GetString(), Crypto.Plaintext(opened));
        Assert.Equal(box, Crypto.Seal(key, sender, id, opened, Convert.FromBase64String(box)[..12]));
        var fresh = new MessageContent("fresh", 42, "");
        Assert.Equal(fresh, Crypto.Open(key, sender, id, Crypto.Seal(key, sender, id, fresh)));
    }

    [Fact]
    public void AvatarRulesVectorsMatch()
    {
        foreach (var rule in Vectors().GetProperty("avatarRules").EnumerateArray())
        {
            Assert.Equal(rule.GetProperty("valid").GetBoolean(), Crypto.IsValidAvatar(rule.GetProperty("avatar").GetString()));
        }
    }

    [Fact]
    public void NameRulesAndMessageParsingMatchVectors()
    {
        var key = new byte[32];
        var sender = new byte[65];
        var nonce = new byte[12];
        const string id = "11234567-89ab-4cde-8f01-23456789abcd";
        foreach (var rule in Vectors().GetProperty("nameRules").EnumerateArray())
        {
            var value = rule.GetProperty("name");
            var expected = rule.GetProperty("normalized").GetString();
            if (value.ValueKind == JsonValueKind.String)
                Assert.Equal(expected, Crypto.NormalizeName(value.GetString()));
            Assert.Equal(rule.GetProperty("valid").GetBoolean(), expected is not null);
            var plain = Encoding.UTF8.GetBytes("{\"text\":\"kept\",\"sentAt\":1,\"name\":" + value.GetRawText() + "}");
            var cipher = new byte[plain.Length];
            var tag = new byte[16];
            using (var aes = new System.Security.Cryptography.AesGcm(key, 16))
                aes.Encrypt(nonce, plain, cipher, tag, Crypto.Aad(sender, id));
            var message = Crypto.Open(key, sender, id, Convert.ToBase64String([.. nonce, .. cipher, .. tag]));
            Assert.Equal("kept", message.Text);
            Assert.Equal(expected, message.Name);
        }
        var content = new MessageContent("hello", 1, "🐱", " Alex ");
        Assert.Equal("Alex", Crypto.Open(key, sender, id, Crypto.Seal(key, sender, id, content, nonce)).Name);
        Assert.Throws<ArgumentException>(() => Crypto.Seal(key, sender, id, content with { Name = " " }, nonce));
    }

    [Theory]
    [InlineData("{\"text\":\"kept\",\"sentAt\":1,\"avatar\":\"🐱🐻\"}")]
    [InlineData("{\"text\":\"kept\",\"sentAt\":1,\"avatar\":7}")]
    public void InvalidAvatarDoesNotRejectMessage(string plaintext)
    {
        var key = new byte[32];
        var sender = new byte[65];
        var id = "11234567-89ab-4cde-8f01-23456789abcd";
        var nonce = new byte[12];
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using (var aes = new System.Security.Cryptography.AesGcm(key, 16))
            aes.Encrypt(nonce, plain, cipher, tag, Crypto.Aad(sender, id));
        var box = Convert.ToBase64String([.. nonce, .. cipher, .. tag]);

        var message = Crypto.Open(key, sender, id, box);
        Assert.Equal("kept", message.Text);
        Assert.Null(message.Avatar);
    }
}
