using System.Text;
using System.Text.Json;
using LittleHearts.Core;
using Xunit;

public class CryptoTests
{
    [Fact]
    public void SharedVectorsMatch()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../shared/testvectors.json")))); var v = doc.RootElement;
        string S(string n) => v.GetProperty(n).GetString()!;
        byte[] B(string n) => Convert.FromBase64String(S(n));
        Assert.Equal(v.GetProperty("emoji").EnumerateArray().Select(e => e.GetString()), Crypto.Emoji);
        var a = B("pubA"); var b = B("pubB");
        Assert.Equal(B("commitment"), Crypto.Commitment(a));
        var shared = Crypto.Shared(B("privateA"), a, b); Assert.Equal(B("shared"), shared); Assert.Equal(shared, Crypto.Shared(B("privateB"), b, a));
        Assert.Equal(B("salt"), Crypto.Salt(a,b)); var key = Crypto.Key(shared,a,b); Assert.Equal(B("key"), key);
        Assert.Equal(B("check"), Crypto.Check(a,b)); Assert.Equal(v.GetProperty("chosenEmoji").EnumerateArray().Select(e => e.GetString()), Crypto.CheckEmoji(a,b));
        Assert.Equal(B("aad"), Crypto.Aad(a,S("id"))); var message = new MessageContent("Hello 👋", 1700000000000); Assert.Equal(S("plaintext"), Crypto.Plaintext(message));
        Assert.Equal(S("box"), Crypto.Seal(key,a,S("id"),message,B("nonce"))); Assert.Equal(message, Crypto.Open(key,a,S("id"),S("box")));
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => Crypto.Open(key,a,S("id"),S("tamperedBox")));
    }
}
