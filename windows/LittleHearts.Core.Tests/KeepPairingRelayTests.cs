using LittleHearts.Core;
using Xunit;

public class KeepPairingRelayTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public ClientData? Data;
        public Task<ClientData?> LoadAsync(CancellationToken ct = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken ct = default)
        {
            Data = data;
            return Task.CompletedTask;
        }
    }
    private static Uri Url => new(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
    private static async Task Until(Func<bool> condition)
    {
        using var c = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!condition())
            await Task.Delay(30, c.Token);
    }

    [RelayFact]
    public async Task KeptStateReconnectsAndLearnsOfAnUnlink()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var a = new CoupleClient(Url, sa);
        await using var b = new CoupleClient(Url, sb);
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);
        await a.CreateAsync();
        await Until(() => a.Code is not null);
        await b.JoinAsync(a.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        await a.ConfirmAsync();
        await b.ConfirmAsync();
        await Until(() => a.State == ClientState.Paired && b.State == ClientState.Paired);
        await a.CompleteAboutYouAsync("Alice", "A");
        await b.CompleteAboutYouAsync("Bob", "B");
        await Until(() => a.PartnerName == "Bob");
        await a.DisposeAsync();

        sa.Data = UninstallCleanup.TrimForReinstall(sa.Data);
        Assert.Null(sa.Data!.PartnerName);
        var again = new CoupleClient(Url, sa);
        await again.StartAsync();
        await Until(() => again.Online && again.PartnerName == "Bob" && again.PartnerOwnAvatar == "B");
        Assert.False(sa.Data!.KeptForReinstall);
        await b.SendMessageAsync("after reinstall");
        await Until(() => again.Received?.Text == "after reinstall");
        await again.DisposeAsync();

        sa.Data = UninstallCleanup.TrimForReinstall(sa.Data);
        await Until(() => !b.PartnerOnline);
        await b.UnlinkAsync();
        await Until(() => b.State == ClientState.Unpaired);
        await using var fresh = new CoupleClient(Url, sa);
        await fresh.StartAsync();
        await Until(() => fresh.State == ClientState.Unpaired);
        Assert.Null(sa.Data!.Token);
        Assert.Null(sa.Data.OwnName);
        Assert.False(fresh.AboutYouCompleted);
    }
}
