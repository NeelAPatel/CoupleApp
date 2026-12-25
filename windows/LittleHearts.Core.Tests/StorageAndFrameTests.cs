using LittleHearts.Core;
using Xunit;

public class StorageAndFrameTests
{
    [Fact]
    public async Task LockedStateFailsWithoutOverwriting()
    {
        var dir = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, b => b, b => b);
            await store.SaveAsync(new ClientData { Token = "saved" });
            await using (var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), store);
                await Assert.ThrowsAnyAsync<IOException>(() => client.StartAsync());
            }
            Assert.Equal("saved", (await store.LoadAsync())!.Token);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Confirmed\":true}")]
    [InlineData("{\"PrivateKey\":\"private\",\"PublicKey\":\"public\",\"PartnerKey\":\"partner\",\"Confirmed\":true}")]
    [InlineData("{\"PrivateKey\":\"private\",\"PublicKey\":\"public\",\"PartnerKey\":null,\"Token\":\"token\",\"Confirmed\":true}")]
    public async Task PartialStateRestoresKeyCopy(string damaged)
    {
        var dir = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, b => b, b => b);
            var paired = new ClientData { PrivateKey = "private", PublicKey = "public", PartnerKey = "partner", Token = "token", Confirmed = true };
            await store.SaveAsync(paired);
            await File.WriteAllTextAsync(path, damaged);
            Assert.Equal("token", (await store.LoadAsync())!.Token);
            Assert.True(File.Exists(Path.Combine(dir, "keys.dat")));
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact]
    public async Task Released102StateLoadsWithoutKeyCopy()
    {
        var dir = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "state.dat");
        try
        {
            await File.WriteAllTextAsync(path, "{\"PrivateKey\":\"private\",\"PublicKey\":\"public\",\"PartnerKey\":\"partner\",\"Token\":\"token\",\"CancelToken\":null,\"SupportId\":null,\"PartnerAvatar\":null,\"PartnerAvatarOverride\":null,\"OwnName\":\"Me\",\"PartnerProfileAt\":null,\"PartnerName\":null,\"AboutYouCompleted\":true,\"Creator\":true,\"Confirmed\":true,\"PairingUnfinished\":false,\"UnlinkPending\":false,\"Received\":null,\"LastReceivedId\":null,\"LastReceivedAt\":null,\"Outgoing\":null,\"Profile\":null,\"Settings\":null,\"LastSent\":null,\"ReceivedAt\":null}");
            var data = await new AtomicFileStorage(path, b => b, b => b).LoadAsync();
            Assert.Equal("token", data!.Token);
            Assert.Equal("partner", data.PartnerKey);
            Assert.True(data.Confirmed);
            Assert.True(File.Exists(Path.Combine(dir, "keys.dat")));
        }
        finally { Directory.Delete(dir, true); }
    }
    [Theory]
    [InlineData("pair.create")]
    [InlineData("pair.code")]
    [InlineData("pair.join")]
    [InlineData("pair.joined")]
    [InlineData("pair.reveal")]
    [InlineData("pair.revealed")]
    [InlineData("pair.confirm")]
    [InlineData("pair.done")]
    [InlineData("pair.cancel")]
    [InlineData("pair.failed")]
    [InlineData("hello")]
    [InlineData("ready")]
    [InlineData("presence")]
    [InlineData("message")]
    [InlineData("send")]
    [InlineData("sent")]
    [InlineData("ack")]
    [InlineData("unlink")]
    [InlineData("unlinked")]
    [InlineData("error")]
    public void FrameRoundTrips(string type)
    {
        var f = new Frame { Type = type, V = 1, Token = "t", Commitment = "c", Code = "c", ExpiresAt = 42, PublicKey = "p", Reason = "r", PartnerOnline = true, SupportId = "ABC234", Id = "i", Box = "b" };
        Assert.Equal(f, Frame.Decode(f.Encode()));
        Assert.Equal(type, Frame.Decode("{\"type\":\"" + type + "\",\"unknown\":123}")!.Type);
    }
    [Theory]
    [InlineData("pair.done")]
    [InlineData("ready")]
    public void SupportIdMayBeOmitted(string type)
    {
        Assert.Null(Frame.Decode("{\"type\":\"" + type + "\"}")!.SupportId);
    }
    [Fact]
    public async Task ProtectedAtomicStorageAndCorruption()
    {
        var dir = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        var path = Path.Combine(dir, "state");
        byte[] Transform(byte[] input) => input.Select(b => (byte)(b ^ 0x5a)).ToArray();
        try
        {
            var store = new AtomicFileStorage(path, Transform, Transform);
            var expected = new ClientData { Token = "secret", SupportId = "ABC234", Received = new("id", "hello", 1) };
            await store.SaveAsync(expected);
            Assert.Equal(expected, await store.LoadAsync());
            Assert.DoesNotContain("secret", System.Text.Encoding.UTF8.GetString(await File.ReadAllBytesAsync(path)));
            await File.WriteAllTextAsync(path, "corrupt");
            Assert.Null(await store.LoadAsync());
        }
        finally { Directory.Delete(dir, true); }
    }
}
