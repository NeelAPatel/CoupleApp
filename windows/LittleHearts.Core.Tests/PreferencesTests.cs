using LittleHearts.Core;
using Xunit;

public sealed class PreferencesTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public ClientData? Data
        {
            get; private set;
        }
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default)
        {
            Data = data;
            return Task.CompletedTask;
        }
    }

    private static void SetData(CoupleClient client, ClientData data) =>
        typeof(CoupleClient).GetField("data", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(client, data);

    [Fact]
    public async Task PartnerNameAndAvatarUseLocalThenReceivedThenDefault()
    {
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), new MemoryStorage());
        SetData(client, new ClientData { Profile = new("Local"), PartnerName = "Received", PartnerAvatar = "🐱" });
        Assert.Equal("Local", client.Profile.Name);
        Assert.Equal("🐱", client.Profile.Avatar);
        SetData(client, new ClientData { Profile = new("Partner"), PartnerName = "Received" });
        Assert.Equal("Received", client.Profile.Name);
        SetData(client, new ClientData { PartnerName = "Received", PartnerAvatar = "🐱", PartnerAvatarOverride = "🦊" });
        Assert.Equal("Received", client.Profile.Name);
        Assert.Equal("🦊", client.Profile.Avatar);
        SetData(client, new ClientData());
        Assert.Equal("Partner", client.Profile.Name);
        Assert.Equal("", client.Profile.Avatar);
    }

    [Fact]
    public async Task PartnerProfileOverridesAreLocalAndResetToTheirReceivedValues()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { PartnerName = "Received", PartnerAvatar = "🐱" });

        await client.SetProfileAsync(new PartnerProfile(" Local ", "🦊"));

        Assert.Equal("Local", client.Profile.Name);
        Assert.Equal("🦊", client.Profile.Avatar);
        Assert.Equal("Received", store.Data!.PartnerName);
        Assert.Equal("🐱", store.Data.PartnerAvatar);
        Assert.Equal("🦊", store.Data.PartnerAvatarOverride);

        await client.ResetPartnerProfileAsync();

        Assert.Null(store.Data!.Profile);
        Assert.Null(store.Data.PartnerAvatarOverride);
        Assert.Equal("Received", client.Profile.Name);
        Assert.Equal("🐱", client.Profile.Avatar);
    }

    [Fact]
    public async Task EmptyOverrideShowsIconAndNullFollowsPartner()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { PartnerAvatar = "🐱" });
        await client.SetProfileAsync(new PartnerProfile("Partner", ""));
        Assert.Equal("", client.Profile.Avatar);
        Assert.Equal("", store.Data!.PartnerAvatarOverride);
        await client.SetProfileAsync(new PartnerProfile("Partner", null));
        Assert.Null(store.Data!.PartnerAvatarOverride);
        Assert.Equal("🐱", client.Profile.Avatar);
    }

    [Fact]
    public async Task EmptyOwnAvatarCanBeSaved()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        Assert.Equal("", client.Settings.Avatar);
        await client.SetSettingsAsync(new AppSettings(Avatar: ""));
        Assert.Equal("", store.Data!.Settings!.Avatar);
        await client.CompleteAboutYouAsync("Sam", "");
        Assert.Equal("", store.Data!.Settings!.Avatar);
    }

    [Fact]
    public async Task ReceivedEmptyAvatarClearsWhileMissingAndInvalidKeepSavedEmoji()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        var own = Crypto.GenerateKeys();
        var partner = Crypto.GenerateKeys();
        var ownPublic = Convert.FromBase64String(own.PublicKey);
        var partnerPublic = Convert.FromBase64String(partner.PublicKey);
        var key = Crypto.Key(Crypto.Shared(Convert.FromBase64String(own.PrivateKey), ownPublic, partnerPublic), ownPublic, partnerPublic);
        SetData(client, new ClientData { PrivateKey = own.PrivateKey, PublicKey = own.PublicKey, PartnerKey = partner.PublicKey, Creator = true, PartnerAvatar = "🐱" });
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Paired);
        async Task Receive(string id, long time, string field)
        {
            var plain = System.Text.Encoding.UTF8.GetBytes($"{{\"text\":\"hello\",\"sentAt\":{time}{field}}}");
            var nonce = new byte[12];
            var cipher = new byte[plain.Length];
            var tag = new byte[16];
            using (var aes = new System.Security.Cryptography.AesGcm(key, 16))
                aes.Encrypt(nonce, plain, cipher, tag, Crypto.Aad(partnerPublic, id));
            var frame = new Frame { Type = "message", Id = id, Box = Convert.ToBase64String([.. nonce, .. cipher, .. tag]) }.Encode();
            var task = (Task)typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(client, [frame])!;
            await Assert.ThrowsAsync<System.Net.WebSockets.WebSocketException>(() => task);
        }
        await Receive("11234567-89ab-4cde-8f01-23456789abcd", 1, "");
        Assert.Equal("🐱", store.Data!.PartnerAvatar);
        await Receive("21234567-89ab-4cde-8f01-23456789abcd", 2, ",\"avatar\":7");
        Assert.Equal("🐱", store.Data!.PartnerAvatar);
        await Receive("31234567-89ab-4cde-8f01-23456789abcd", 3, ",\"avatar\":\"\"");
        Assert.Null(store.Data!.PartnerAvatar);
        Assert.Equal("", client.Profile.Avatar);
    }

    [Fact]
    public async Task AboutYouCompletionSavesTrimmedOwnNameAndAvatarOrCanBeSkipped()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        await client.CompleteAboutYouAsync("  Sam  ", "🦊");
        Assert.True(client.AboutYouCompleted);
        Assert.Equal("Sam", client.OwnName);
        Assert.Equal("🦊", client.Settings.Avatar);

        SetData(client, new ClientData { Settings = new(Avatar: "🐱") });
        await client.SkipAboutYouAsync("Default");
        Assert.Equal("Default", store.Data!.OwnName);
        Assert.Equal("🐱", store.Data.Settings!.Avatar);
        SetData(client, new ClientData { OwnName = "Jo", Settings = new(Avatar: "🐱") });
        await client.SkipAboutYouAsync("Default");
        Assert.True(client.AboutYouCompleted);
        Assert.Equal("Default", client.OwnName);
        Assert.Equal("🐱", client.Settings.Avatar);
    }

    [Fact]
    public async Task NamesTravelWithMessagesAndOnlyAcceptedMessagesUpdatePartner()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        var own = Crypto.GenerateKeys();
        var partner = Crypto.GenerateKeys();
        var ownPublic = Convert.FromBase64String(own.PublicKey);
        var partnerPublic = Convert.FromBase64String(partner.PublicKey);
        var key = Crypto.Key(Crypto.Shared(Convert.FromBase64String(own.PrivateKey), ownPublic, partnerPublic), ownPublic, partnerPublic);
        SetData(client, new ClientData { PrivateKey = own.PrivateKey, PublicKey = own.PublicKey, PartnerKey = partner.PublicKey, Creator = true });
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Paired);
        await client.SetOwnNameAsync(" Sam ");
        await client.SendMessageAsync("hello");
        Assert.Equal("Sam", Crypto.Open(key, ownPublic, store.Data!.Outgoing!.Id, store.Data.Outgoing.Box).Name);

        async Task Receive(string id, long time, string? name)
        {
            var box = Crypto.Seal(key, partnerPublic, id, new("message", time, Name: name));
            var frame = new Frame { Type = "message", Id = id, Box = box }.Encode();
            var task = (Task)typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(client, [frame])!;
            await Assert.ThrowsAsync<System.Net.WebSockets.WebSocketException>(() => task);
        }
        await Receive("11234567-89ab-4cde-8f01-23456789abcd", 10, "Alex");
        await Receive("21234567-89ab-4cde-8f01-23456789abcd", 11, null);
        await Receive("31234567-89ab-4cde-8f01-23456789abcd", 9, "Old");
        await Receive("21234567-89ab-4cde-8f01-23456789abcd", 12, "Duplicate");
        Assert.Equal("Alex", client.PartnerName);
        await client.ClearAsync();
        Assert.Equal("Alex", store.Data!.PartnerName);
    }

    [Fact]
    public async Task SettingsClearExpiredMessageAndKeepPairing()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { Token = "token", PrivateKey = "key", Received = new("id", "text", 1), ReceivedAt = DateTimeOffset.UtcNow.AddHours(-2).ToUnixTimeMilliseconds() });
        await client.SetSettingsAsync(new(AutoClear: AutoClear.OneHour));
        Assert.Null(client.Received);
        Assert.Null(store.Data!.Received);
        Assert.Equal("token", store.Data.Token);
        await client.SetProfileAsync(new("Alex", "🐱"));
        Assert.Equal("Alex", store.Data!.Profile!.Name);
    }

    [Fact]
    public async Task TimerClearsAndPersistsReceivedMessage()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { Received = new("id", "text", 1), ReceivedAt = DateTimeOffset.UtcNow.AddHours(-1).AddMilliseconds(400).ToUnixTimeMilliseconds() });
        var cleared = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Changed += () => { if (client.Received is null) cleared.TrySetResult(); };
        await client.SetSettingsAsync(new(AutoClear: AutoClear.OneHour));
        await cleared.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Null(store.Data!.Received);
    }

    [Fact]
    public void DefaultsAndExpiryAreConsistent()
    {
        Assert.Equal(new AppSettings(AppTheme.System, AutoClear.Never, true), new AppSettings());
        Assert.Null(MessageExpiry.Remaining(AutoClear.Never, 0, 90000000));
        Assert.Equal(TimeSpan.FromMinutes(30), MessageExpiry.Remaining(AutoClear.OneHour, 0, 1800000));
        Assert.Equal(TimeSpan.Zero, MessageExpiry.Remaining(AutoClear.EightHours, 0, 28800000));
        Assert.Equal(TimeSpan.FromHours(24), MessageExpiry.Remaining(AutoClear.TwentyFourHours, 1000, 0));
    }

    [Fact]
    public async Task StorageRoundTripsPreferencesAndSurvivesMalformedFields()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "state");
        var store = new AtomicFileStorage(path, b => b, b => b);
        try
        {
            var expected = new ClientData { Token = "pair-token", PrivateKey = "key", OwnName = "Sam", PartnerName = "Alex", Profile = new("Alex"), PartnerAvatar = "🐱", PartnerAvatarOverride = "🐰", AboutYouCompleted = true, Settings = new(AppTheme.Dark, AutoClear.EightHours, false, true, AppBackground.Acrylic, "🦊"), LastSent = new("id", "hello", 123, SendStatus.Held), ReceivedAt = 456 };
            await store.SaveAsync(expected);
            Assert.Equal(expected, await store.LoadAsync());
            await File.WriteAllTextAsync(path, "{\"PublicKey\":null,\"PartnerKey\":null,\"Confirmed\":false,\"Token\":\"pair-token\",\"PrivateKey\":\"key\",\"Settings\":[],\"LastSent\":42}");
            var loaded = await store.LoadAsync();
            Assert.Equal("pair-token", loaded!.Token);
            Assert.Equal("key", loaded.PrivateKey);
            Assert.Null(loaded.Settings);
            Assert.Null(loaded.LastSent);
            await File.WriteAllTextAsync(path, "{\"PrivateKey\":null,\"PublicKey\":null,\"PartnerKey\":null,\"Token\":null,\"Confirmed\":false,\"Settings\":{\"Theme\":2,\"AutoClear\":1,\"StartAtLogin\":false}}");
            var oldSettings = (await store.LoadAsync())!.Settings!;
            Assert.False(oldSettings.ShowInTaskbar);
            Assert.Equal(AppBackground.Mica, oldSettings.Background);
            await File.WriteAllTextAsync(path, "{\"PrivateKey\":null,\"PublicKey\":null,\"PartnerKey\":null,\"Token\":null,\"Confirmed\":false,\"Settings\":{\"Avatar\":\"😇\"}}");
            Assert.Equal("😇", (await store.LoadAsync())!.Settings!.Avatar);
            await File.WriteAllTextAsync(path, "{\"PublicKey\":null,\"PartnerKey\":null,\"Confirmed\":false,\"Token\":\"old-token\",\"PrivateKey\":\"old-key\"}");
            Assert.Equal("old-token", (await store.LoadAsync())!.Token);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    [Fact]
    public async Task UnlinkDeletesOwnAndPartnerAvatars()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { Token = "pair-token", PrivateKey = "key", PartnerName = "Alex", PartnerAvatar = "🐱", PartnerAvatarOverride = "🐰", Profile = new("Alex"), AboutYouCompleted = true, Settings = new(Avatar: "🦊") });
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Paired);

        await client.SetOwnNameAsync("  Sam  ");
        Assert.Equal("Sam", store.Data!.OwnName);
        await Assert.ThrowsAsync<ArgumentException>(() => client.SetOwnNameAsync(" "));
        Assert.Equal("Sam", client.OwnName);

        await client.UnlinkAsync();

        Assert.Equal("", store.Data!.Settings!.Avatar);
        Assert.Null(store.Data.PartnerAvatar);
        Assert.Null(store.Data.PartnerAvatarOverride);
        Assert.Null(store.Data.OwnName);
        Assert.Null(store.Data.PartnerName);
        Assert.Null(store.Data.Profile);
        Assert.False(store.Data.AboutYouCompleted);
        await (Task)typeof(CoupleClient).GetMethod("Reset", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(client, null)!;
        Assert.Equal("", store.Data!.Settings!.Avatar);
        Assert.Null(store.Data.PartnerAvatar);
    }
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AboutYouRejectsBlankNames(string? name)
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        await Assert.ThrowsAsync<ArgumentException>(() => client.CompleteAboutYouAsync(name, ""));
        Assert.False(client.AboutYouCompleted);
        Assert.Null(store.Data);
    }
}
