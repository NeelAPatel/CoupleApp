using LittleHearts.Core;
using Xunit;

public sealed class PreferencesTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public ClientData? Data { get; private set; }
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default) { Data = data; return Task.CompletedTask; }
    }

    private static void SetData(CoupleClient client, ClientData data) =>
        typeof(CoupleClient).GetField("data", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(client, data);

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
            var expected = new ClientData { Token = "pair-token", PrivateKey = "key", Profile = new("Alex", "🐱"), PartnerAvatar = "🐱", Settings = new(AppTheme.Dark, AutoClear.EightHours, false, true, AppBackground.Acrylic, "🦊"), LastSent = new("id", "hello", 123, SendStatus.Held), ReceivedAt = 456 };
            await store.SaveAsync(expected);
            Assert.Equal(expected, await store.LoadAsync());
            await File.WriteAllTextAsync(path, "{\"Token\":\"pair-token\",\"PrivateKey\":\"key\",\"Settings\":[],\"LastSent\":42}");
            var loaded = await store.LoadAsync();
            Assert.Equal("pair-token", loaded!.Token);
            Assert.Equal("key", loaded.PrivateKey);
            Assert.Null(loaded.Settings);
            Assert.Null(loaded.LastSent);
            await File.WriteAllTextAsync(path, "{\"Settings\":{\"Theme\":2,\"AutoClear\":1,\"StartAtLogin\":false}}");
            var oldSettings = (await store.LoadAsync())!.Settings!;
            Assert.False(oldSettings.ShowInTaskbar);
            Assert.Equal(AppBackground.Mica, oldSettings.Background);
            await File.WriteAllTextAsync(path, "{\"Token\":\"old-token\",\"PrivateKey\":\"old-key\"}");
            Assert.Equal("old-token", (await store.LoadAsync())!.Token);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    [Fact]
    public async Task OwnAvatarSurvivesUnlinkAndPartnerAvatarIsDeleted()
    {
        var store = new MemoryStorage();
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), store);
        SetData(client, new ClientData { Token = "pair-token", PrivateKey = "key", PartnerAvatar = "🐱", Profile = new("Alex", "🐱"), Settings = new(Avatar: "🦊") });
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Paired);

        await client.UnlinkAsync();

        Assert.Equal("🦊", store.Data!.Settings!.Avatar);
        Assert.Null(store.Data.PartnerAvatar);
        Assert.Null(store.Data.Profile);
        await (Task)typeof(CoupleClient).GetMethod("Reset", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(client, null)!;
        Assert.Equal("🦊", store.Data!.Settings!.Avatar);
        Assert.Null(store.Data.PartnerAvatar);
    }
}
