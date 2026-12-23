using LittleHearts.Core;
using Xunit;

public sealed class RelayFactAttribute : FactAttribute
{
    public RelayFactAttribute() { if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY"))) Skip = "Set LITTLEHEARTS_TEST_RELAY to run relay integration tests"; }
}
public class RelayTests
{
    private sealed class MemoryStorage : IClientStorage
    {
        public ClientData? Data;
        public Task<ClientData?> LoadAsync(CancellationToken ct = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken ct = default) { Data = data; return Task.CompletedTask; }
    }
    private static Uri Url => new(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
    private static async Task Until(Func<bool> condition) { using var c = new CancellationTokenSource(TimeSpan.FromSeconds(20)); while (!condition()) await Task.Delay(30,c.Token); }
    private static async Task Pair(CoupleClient a, CoupleClient b) { await a.StartAsync(); await b.StartAsync(); await Until(() => a.Online && b.Online); await a.CreateAsync(); await Until(() => a.Code is not null); await b.JoinAsync(a.Code!); await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing); Assert.Equal(a.Emoji, b.Emoji); await a.ConfirmAsync(); await b.ConfirmAsync(); await Until(() => a.State == ClientState.Paired && b.State == ClientState.Paired); }
    [RelayFact]
    public async Task PairSendOfflineLatestRestartAndUnlinkOnline()
    {
        var sa = new MemoryStorage(); var sb = new MemoryStorage(); await using var a = new CoupleClient(Url,sa); var b = new CoupleClient(Url,sb); await Pair(a,b);
        await a.SendMessageAsync("first"); await Until(() => b.Received?.Text == "first" && a.Outgoing is null);
        await b.DisposeAsync(); await Until(() => !a.PartnerOnline);
        await a.SendMessageAsync("older"); await Until(() => a.Outgoing is null); await a.SendMessageAsync("latest"); await Until(() => a.Outgoing is null);
        await using var restarted = new CoupleClient(Url,sb); await restarted.StartAsync(); await Until(() => restarted.Received?.Text == "latest");
        await restarted.ClearAsync(); Assert.Null(sb.Data!.Received); await restarted.UnlinkAsync(); await Until(() => a.State == ClientState.Unpaired && restarted.State == ClientState.Unpaired);
    }
    [RelayFact]
    public async Task OfflineUnlinkAndResendAfterRestart()
    {
        var sa = new MemoryStorage(); var sb = new MemoryStorage(); var a = new CoupleClient(Url,sa); var b = new CoupleClient(Url,sb); await Pair(a,b); await a.DisposeAsync();
        var id = Guid.NewGuid().ToString(); var d = sa.Data!; var own = Convert.FromBase64String(d.PublicKey!); var other = Convert.FromBase64String(d.PartnerKey!); var key = Crypto.Key(Crypto.Shared(Convert.FromBase64String(d.PrivateKey!),own,other), own,other);
        sa.Data = d with { Outgoing = new(id, Crypto.Seal(key,own,id,new("resend",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))) };
        var restarted = new CoupleClient(Url,sa); await restarted.StartAsync(); await Until(() => b.Received?.Text == "resend" && restarted.Outgoing is null);
        await b.DisposeAsync(); await Until(() => !restarted.PartnerOnline); await restarted.DisposeAsync();
        await using (var offline = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"),sa)) { await offline.StartAsync(); await offline.UnlinkAsync(); Assert.True(sa.Data!.UnlinkPending); Assert.Null(sa.Data.PrivateKey); Assert.Null(sa.Data.PartnerKey); }
        await using var pending = new CoupleClient(Url,sa); await pending.StartAsync(); await Until(() => pending.State == ClientState.Unpaired);
        await using var otherRestarted = new CoupleClient(Url,sb); await otherRestarted.StartAsync(); await Until(() => otherRestarted.State == ClientState.Unpaired);
    }
    [RelayFact]
    public async Task BadCodeAndCancel()
    {
        await using var a = new CoupleClient(Url,new MemoryStorage()); await using var b = new CoupleClient(Url,new MemoryStorage()); await a.StartAsync(); await b.StartAsync(); await Until(() => a.Online && b.Online);
        await b.JoinAsync("bad"); await Until(() => b.Error == "bad_code"); await a.CreateAsync(); await Until(() => a.Code is not null); await b.JoinAsync(a.Code!); await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing); await b.CancelAsync(); await Until(() => a.State == ClientState.Unpaired && a.Error == "cancelled");
    }
}
