using System.Reflection;
using LittleHearts.Core;
using Xunit;

public sealed class PairExpiryTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult<ClientData?>(null);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static Task Receive(CoupleClient client, string frame) =>
        (Task)typeof(CoupleClient).GetMethod("OnFrame", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(client, [frame])!;

    [Fact]
    public async Task ExpiredPreviousCodeDoesNotInterruptRenewal()
    {
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), new MemoryStorage());
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Creating);

        await Receive(client, "{\"type\":\"pair.failed\",\"reason\":\"expired\"}");
        await Receive(client, $"{{\"type\":\"pair.code\",\"code\":\"ABC234\",\"expiresAt\":{DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeMilliseconds()}}}");

        Assert.Equal(ClientState.Creating, client.State);
        Assert.Equal("ABC234", client.Code);
        Assert.Null(client.Error);
    }

    [Fact]
    public async Task ExpiredDisplayedCodeResetsClient()
    {
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), new MemoryStorage());
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Creating);
        await Receive(client, $"{{\"type\":\"pair.code\",\"code\":\"ABC234\",\"expiresAt\":{DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeMilliseconds()}}}");

        await Receive(client, "{\"type\":\"pair.failed\",\"reason\":\"expired\"}");

        Assert.Equal(ClientState.Unpaired, client.State);
        Assert.Null(client.Code);
        Assert.Equal("expired", client.Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExpiredAfterJoinResetsCreatorAndJoiner(bool creator)
    {
        await using var client = new CoupleClient(new Uri("ws://localhost:1"), new MemoryStorage());
        typeof(CoupleClient).GetField("data", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(client,
            new ClientData { Creator = creator, Token = "token", PrivateKey = "private", PartnerKey = "partner" });
        typeof(CoupleClient).GetProperty(nameof(CoupleClient.State))!.SetValue(client, ClientState.Comparing);

        await Receive(client, "{\"type\":\"pair.failed\",\"reason\":\"expired\"}");

        Assert.Equal(ClientState.Unpaired, client.State);
        Assert.Null(client.Code);
        Assert.Equal("expired", client.Error);
    }
}
