using System.Reflection;
using System.Text.Json;
using LittleHearts.Core;
using Xunit;

public sealed class PairResetTests
{
    private sealed class MemoryStorage(ClientData? initial) : IClientStorage
    {
        public ClientData? Data = initial;
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default) { Data = data; return Task.CompletedTask; }
    }

    private static readonly Uri Offline = new("ws://127.0.0.1:1/ws");
    private static ClientData Pair(bool unfinished = true) => new()
    {
        Token = "token", PrivateKey = "private", PublicKey = "public", PartnerKey = "partner",
        Confirmed = true, PairingUnfinished = unfinished
    };

    [Fact]
    public async Task RestartTurnsUnfinishedPairIntoDurableCancelBeforeConnecting()
    {
        var storage = new MemoryStorage(Pair());
        await using var client = new CoupleClient(Offline, storage);
        await client.StartAsync();
        Assert.Equal(ClientState.Unpaired, client.State);
        Assert.Equal("token", storage.Data!.CancelToken);
        Assert.Null(storage.Data.Token);
        Assert.Null(storage.Data.PrivateKey);
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.JoinAsync("ABC234"));
    }

    [Fact]
    public async Task LegacyPairWithoutMarkerIsNeverResetEvenWithoutAboutYou()
    {
        var legacy = JsonSerializer.Deserialize<ClientData>("{\"Token\":\"token\",\"PrivateKey\":\"private\",\"Confirmed\":true}")!;
        var storage = new MemoryStorage(legacy);
        await using var client = new CoupleClient(Offline, storage);
        await client.StartAsync();
        await client.QuitAsync();
        Assert.Equal(ClientState.Paired, client.State);
        Assert.Equal("token", storage.Data!.Token);
        Assert.Null(storage.Data.CancelToken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompletingOrSkippingAboutYouKeepsPairOnNextStart(bool skip)
    {
        var storage = new MemoryStorage(null);
        await using (var client = new CoupleClient(Offline, storage))
        {
            typeof(CoupleClient).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(client, Pair());
            typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Paired);
            if (skip) await client.SkipAboutYouAsync("Alice");
            else await client.CompleteAboutYouAsync("Alice", "A");
            await client.QuitAsync();
        }
        await using var restarted = new CoupleClient(Offline, storage);
        await restarted.StartAsync();
        Assert.Equal(ClientState.Paired, restarted.State);
        Assert.False(storage.Data!.PairingUnfinished);
        Assert.Null(storage.Data.CancelToken);
    }

    [Fact]
    public async Task OfflineQuitPersistsCancelToken()
    {
        var storage = new MemoryStorage(null);
        await using var client = new CoupleClient(Offline, storage);
        typeof(CoupleClient).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(client, Pair());
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Comparing);
        await client.QuitAsync();
        Assert.Equal("token", storage.Data!.CancelToken);
        Assert.Equal(ClientState.Unpaired, client.State);
    }

    [Fact]
    public async Task DisconnectDoesNotCancelConfirmedPairing()
    {
        var storage = new MemoryStorage(null);
        await using var client = new CoupleClient(Offline, storage);
        typeof(CoupleClient).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(client, Pair());
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Comparing);
        var disconnect = (Task)typeof(CoupleClient).GetMethod("OnDisconnected", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(client, [null])!;
        await disconnect;
        Assert.Equal(ClientState.Comparing, client.State);
        Assert.False(client.CancelPending);
    }
}
