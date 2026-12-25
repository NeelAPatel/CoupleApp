using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using LittleHearts.Core;
using Xunit;

// Tests for breaks that the rest of the suite did not notice. Frames are handed straight
// to the client, standing in for a relay that lies.
public sealed class TamperTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public ClientData? Data;
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default)
        {
            Data = data;
            return Task.CompletedTask;
        }
    }

    private static readonly Uri Offline = new("ws://127.0.0.1:1/ws");
    private static byte[] B(string value) => Convert.FromBase64String(value);

    private static CoupleClient Client(ClientData data, ClientState state)
    {
        var client = new CoupleClient(Offline, new MemoryStorage());
        typeof(CoupleClient).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(client, data);
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, state);
        return client;
    }

    private static async Task Receive(CoupleClient client, Frame frame)
    {
        try
        {
            await (Task)typeof(CoupleClient).GetMethod("OnFrame", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(client, [frame.Encode()])!;
        }
        catch (WebSocketException) { } // The client has no socket to answer on.
    }

    [Fact]
    public async Task ForgedOrPlaintextMessagesAreNeverShown()
    {
        var me = Crypto.GenerateKeys();
        var partner = Crypto.GenerateKeys();
        await using var client = Client(new()
        {
            Token = "token",
            PrivateKey = me.PrivateKey,
            PublicKey = me.PublicKey,
            PartnerKey = partner.PublicKey,
            Creator = true,
            Confirmed = true
        }, ClientState.Paired);
        var key = Crypto.Key(Crypto.Shared(B(partner.PrivateKey), B(partner.PublicKey), B(me.PublicKey)), B(me.PublicKey), B(partner.PublicKey));
        var id = "11234567-89ab-4cde-8f01-23456789abcd";
        var genuine = Crypto.Seal(key, B(partner.PublicKey), id, new("hello", 1));
        var tampered = B(genuine);
        tampered[^1] ^= 1;
        foreach (var box in new[] { Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"text\":\"forged by the server\",\"sentAt\":1}")), Convert.ToBase64String(tampered) })
        {
            await Receive(client, new()
            {
                Type = "message",
                Id = id,
                Box = box
            });
            Assert.Null(client.Received);
        }
        await Receive(client, new()
        {
            Type = "message",
            Id = id,
            Box = genuine
        });
        Assert.Equal("hello", client.Received?.Text);
    }

    [Fact]
    public void EverySealUsesAFreshNonce()
    {
        var key = new byte[32];
        var sender = new byte[65];
        var id = "11234567-89ab-4cde-8f01-23456789abcd";
        var messages = Enumerable.Range(0, 3).Select(_ => Crypto.Seal(key, sender, id, new("same", 1))).Select(box => Convert.ToHexString(B(box)[..12]));
        var profiles = Enumerable.Range(0, 3).Select(_ => Crypto.SealProfile(key, sender, new(1))).Select(box => Convert.ToHexString(B(box)[..12]));
        Assert.Equal(6, messages.Concat(profiles).Distinct().Count());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task JoinerRejectsAKeyThatDoesNotMatchTheCommitment(bool honest)
    {
        var me = Crypto.GenerateKeys();
        var creator = Crypto.GenerateKeys();
        var swapped = Crypto.GenerateKeys();
        await using var client = Client(new()
        {
            Token = "token",
            PrivateKey = me.PrivateKey,
            PublicKey = me.PublicKey
        }, ClientState.Joining);
        var committed = Convert.ToBase64String(Crypto.Commitment(B(creator.PublicKey)));
        await Receive(client, new()
        {
            Type = "pair.revealed",
            PublicKey = honest ? creator.PublicKey : swapped.PublicKey,
            Commitment = committed
        });
        Assert.Equal(honest, client.State == ClientState.Comparing);
        Assert.Equal(honest, client.Emoji.Length == 4);
    }

    [Fact]
    public async Task SavedFieldNamesFromThisVersionStillLoad()
    {
        // Literal names as written by today's build. Renaming one would lose an existing pairing on update.
        const string saved = """
            {"PrivateKey":"private","PublicKey":"public","PartnerKey":"partner","Token":"token","CancelToken":"cancel",
             "SupportId":"ABC234","PartnerAvatar":"A","PartnerAvatarOverride":"B","OwnName":"Me","PartnerProfileAt":5,
             "PartnerName":"You","AboutYouCompleted":true,"Creator":true,"Confirmed":true,"PairingUnfinished":true,"UnlinkPending":true,
             "Received":{"Id":"r","Text":"hi","SentAt":1},"LastReceivedId":"r","LastReceivedAt":2,
             "Outgoing":{"Id":"o","Box":"box"},"Profile":{"Name":"Nick","Avatar":"C"},
             "Settings":{"Theme":2,"AutoClear":1,"StartAtLogin":false,"ShowInTaskbar":true,"Background":1,"Avatar":"D","SendAnimation":1,"SendAnimationSource":0,"Notifications":false,"HideMessage":true,"HidePartnerName":true},
             "LastSent":{"Id":"o","Text":"yo","SentAt":3,"Status":2},"ReceivedAt":4}
            """;
        var path = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        try
        {
            await File.WriteAllTextAsync(path, saved);
            var loaded = await new AtomicFileStorage(path, b => b, b => b).LoadAsync();
            Assert.Equal(new ClientData
            {
                PrivateKey = "private",
                PublicKey = "public",
                PartnerKey = "partner",
                Token = "token",
                CancelToken = "cancel",
                SupportId = "ABC234",
                PartnerAvatar = "A",
                PartnerAvatarOverride = "B",
                OwnName = "Me",
                PartnerProfileAt = 5,
                PartnerName = "You",
                AboutYouCompleted = true,
                Creator = true,
                Confirmed = true,
                PairingUnfinished = true,
                UnlinkPending = true,
                Received = new("r", "hi", 1),
                LastReceivedId = "r",
                LastReceivedAt = 2,
                Outgoing = new("o", "box"),
                Profile = new("Nick", "C"),
                Settings = new(AppTheme.Dark, AutoClear.OneHour, false, true, AppBackground.Acrylic, "D", SendAnimationType.Gravity, SendAnimationSource.TypedText, false, true, true),
                LastSent = new("o", "yo", 3, SendStatus.Held),
                ReceivedAt = 4
            }, loaded);
        }
        finally { File.Delete(path); }
    }
}
