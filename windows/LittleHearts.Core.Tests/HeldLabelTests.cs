using LittleHearts.Core;
using Xunit;

public class HeldLabelTests
{
    private sealed class MemoryStorage(ClientData initial) : IClientStorage
    {
        public ClientData Data = initial;
        public int Saves
        {
            get; private set;
        }
        public Task<ClientData?> LoadAsync(CancellationToken ct = default) => Task.FromResult<ClientData?>(Data);
        public Task SaveAsync(ClientData data, CancellationToken ct = default)
        {
            Data = data;
            Saves++;
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData("presence")]
    [InlineData("ready")]
    public async Task OnlinePartnerChangesDeliveredHeldMessageToSent(string frameType)
    {
        var storage = new MemoryStorage(new ClientData { LastSent = new("id", "hello", 1, SendStatus.Held) });
        await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        LoadData(client, storage.Data);
        var notified = false;
        client.Changed += () => notified = true;

        await Deliver(client, $"{{\"type\":\"{frameType}\",\"partnerOnline\":true}}");

        Assert.Equal(SendStatus.Sent, client.LastSent?.Status);
        Assert.Equal(SendStatus.Sent, storage.Data.LastSent?.Status);
        Assert.Equal(1, storage.Saves);
        Assert.True(notified);
    }

    [Fact]
    public async Task PendingMessageIsNotChangedWhenPartnerComesOnline()
    {
        var storage = new MemoryStorage(new ClientData
        {
            Outgoing = new("id", "box"),
            LastSent = new("id", "hello", 1, SendStatus.Held)
        });
        await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        LoadData(client, storage.Data);

        await Deliver(client, "{\"type\":\"presence\",\"partnerOnline\":true}");

        Assert.Equal(SendStatus.Held, client.LastSent?.Status);
        Assert.Equal(0, storage.Saves);

    }

    [Theory]
    [InlineData("presence")]
    [InlineData("ready")]
    public async Task ErrorMessageIsNotChanged(string frameType)
    {
        var storage = new MemoryStorage(new ClientData { LastSent = new("id", "hello", 1, SendStatus.Error) });
        await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        LoadData(client, storage.Data);

        await Deliver(client, $"{{\"type\":\"{frameType}\",\"partnerOnline\":true}}");

        Assert.Equal(SendStatus.Error, client.LastSent?.Status);
        Assert.Equal(0, storage.Saves);
    }

    [Fact]
    public async Task OfflinePartnerKeepsHeldStatus()
    {
        var storage = new MemoryStorage(new ClientData { LastSent = new("id", "hello", 1, SendStatus.Held) });
        await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        LoadData(client, storage.Data);

        await Deliver(client, "{\"type\":\"presence\",\"partnerOnline\":false}");

        Assert.Equal(SendStatus.Held, client.LastSent?.Status);
        Assert.Equal(0, storage.Saves);
    }

    private static Task Deliver(CoupleClient client, string json)
    {
        var handler = typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        return (Task)handler.Invoke(client, [json])!;
    }

    private static void LoadData(CoupleClient client, ClientData data) =>
        typeof(CoupleClient).GetField("data", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(client, data);
}
