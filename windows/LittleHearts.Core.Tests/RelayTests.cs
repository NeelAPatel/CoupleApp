using LittleHearts.Core;
using System.Collections.Concurrent;
using Xunit;

public sealed class RelayFactAttribute : FactAttribute
{
    public RelayFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")))
            Skip = "Set LITTLEHEARTS_TEST_RELAY to run relay integration tests";
    }
}
public class RelayTests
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
    private sealed class MemoryLogger : IClientLogger
    {
        public ConcurrentQueue<ClientLogEntry> Entries { get; } = new();
        public void Write(ClientLogEntry entry) => Entries.Enqueue(entry);
    }
    private static Uri Url => new(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
    private static async Task Until(Func<bool> condition)
    {
        using var c = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!condition())
            await Task.Delay(30, c.Token);
    }
    private static async Task Pair(CoupleClient a, CoupleClient b)
    {
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);
        await a.CreateAsync();
        await Until(() => a.Code is not null);
        await b.JoinAsync(a.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        Assert.Equal(a.Emoji, b.Emoji);
        await a.ConfirmAsync();
        await b.ConfirmAsync();
        await Until(() => a.State == ClientState.Paired && b.State == ClientState.Paired);
    }
    [RelayFact]
    public async Task UninstallUnlinksPartner()
    {
        var storage = new MemoryStorage();
        var original = new CoupleClient(Url, storage);
        await using var partner = new CoupleClient(Url, new MemoryStorage());
        await Pair(original, partner);
        await original.DisposeAsync();
        await using var uninstall = new CoupleClient(Url, storage);
        await UninstallUnlink.RunAsync(uninstall, TimeSpan.FromSeconds(5));
        await Until(() => partner.State == ClientState.Unpaired);
        Assert.Equal(ClientState.Unpaired, uninstall.State);
    }

    [RelayFact]
    public async Task UninstallReturnsWhenRelayIsUnreachable()
    {
        var storage = new MemoryStorage();
        var original = new CoupleClient(Url, storage);
        await using var partner = new CoupleClient(Url, new MemoryStorage());
        await Pair(original, partner);
        await original.DisposeAsync();
        await using var uninstall = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await UninstallUnlink.RunAsync(uninstall, TimeSpan.FromMilliseconds(300));
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
        Assert.Equal(ClientState.UnlinkPending, uninstall.State);
    }
    [RelayFact]
    public async Task ProfilesAndEdits()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        await using var a = new CoupleClient(Url, sa);
        await using var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await a.CompleteAboutYouAsync("Alice", "A");
        await Until(() => b.PartnerName == "Alice" && b.PartnerOwnAvatar == "A");
        await b.CompleteAboutYouAsync("Bob", "B");
        await Until(() => a.PartnerName == "Bob" && a.PartnerOwnAvatar == "B");
        Assert.Null(a.Received);
        Assert.Null(b.Received);
        await a.CompleteAboutYouAsync("Edited", "C");
        await a.SkipAboutYouAsync("ignored");
        await Task.Delay(500);
        Assert.Equal("Alice", b.PartnerName);
    }

    [RelayFact]
    public async Task OfflineProfileAndHeldMessageSurviveRestart()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var a = new CoupleClient(Url, sa);
        var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await b.SkipAboutYouAsync("Bob");
        await b.DisposeAsync();
        await Until(() => !a.PartnerOnline);
        await a.CompleteAboutYouAsync("Old", "A");
        await a.SendMessageAsync("held");
        await Until(() => a.Outgoing is null);
        await Task.Delay(100);
        await a.CompleteAboutYouAsync("New", "B");
        await a.DisposeAsync();
        await using var restartedA = new CoupleClient(Url, sa);
        await restartedA.StartAsync();
        await Until(() => restartedA.Online && restartedA.State == ClientState.Paired);
        await Task.Delay(500);
        await using (var restartedB = new CoupleClient(Url, sb))
        {
            await restartedB.StartAsync();
            await Until(() => restartedB.Received?.Text == "held" && restartedB.PartnerName == "New");
            Assert.Equal("B", restartedB.PartnerOwnAvatar);
            await restartedB.SetProfileAsync(new PartnerProfile("Nickname", "C"));
            Assert.Equal("Nickname", restartedB.Profile.Name);
            Assert.Equal("C", restartedB.Profile.Avatar);
        }
        await using var again = new CoupleClient(Url, sb);
        await again.StartAsync();
        await Until(() => again.Online && again.State == ClientState.Paired && again.PartnerName == "New");
        Assert.Equal("Nickname", again.Profile.Name);
        Assert.Equal("C", again.Profile.Avatar);
        Assert.Equal("held", again.Received?.Text);
    }

    [RelayFact]
    public async Task RestartBeforeAboutYouKeepsBothSidesPaired()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var a = new CoupleClient(Url, sa);
        await using var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await b.SkipAboutYouAsync("Bob");
        await a.QuitAsync();
        await a.DisposeAsync();
        await Until(() => !b.PartnerOnline);
        await b.SendMessageAsync("held during setup");
        await Until(() => b.Outgoing is null);
        await using var restarted = new CoupleClient(Url, sa);
        await restarted.StartAsync();
        await Until(() => restarted.Online && restarted.State == ClientState.Paired && b.State == ClientState.Paired && restarted.Received?.Text == "held during setup");
        Assert.False(restarted.AboutYouCompleted);
    }

    [RelayFact]
    public async Task RemoteUnlinkThenReversePairStartsUnconfirmed()
    {
        var storage = new MemoryStorage();
        await using var a = new CoupleClient(Url, storage);
        await using var b = new CoupleClient(Url, new MemoryStorage());
        await Pair(a, b);
        await b.UnlinkAsync();
        await Until(() => a.State == ClientState.Unpaired && b.State == ClientState.Unpaired);
        Assert.Null(a.Code);
        Assert.False(storage.Data!.Confirmed);
        Assert.Null(storage.Data.Token);
        await b.CreateAsync();
        await Until(() => b.Code is not null);
        await a.JoinAsync(b.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        Assert.False(a.PairConfirmationSent);
        await a.ConfirmAsync();
        Assert.True(a.PairConfirmationSent);
        await a.CancelAsync();
        await Until(() => a.State == ClientState.Unpaired && !a.CancelPending);
        Assert.False(a.PairConfirmationSent);
    }
    [RelayFact]
    public async Task StartOverAfterConfirmCancelsBoth()
    {
        await using var a = new CoupleClient(Url, new MemoryStorage());
        await using var b = new CoupleClient(Url, new MemoryStorage());
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);
        await a.CreateAsync();
        await Until(() => a.Code is not null);
        await b.JoinAsync(a.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        await a.ConfirmAsync();
        await a.CancelAsync();
        await Until(() => a.State == ClientState.Unpaired && !a.CancelPending && b.State == ClientState.Unpaired);
    }
    [RelayFact]
    public async Task QuitAfterPairDoneKeepsPair()
    {
        var storage = new MemoryStorage();
        var a = new CoupleClient(Url, storage);
        await using var b = new CoupleClient(Url, new MemoryStorage());
        await Pair(a, b);
        await b.SkipAboutYouAsync("Bob");
        await a.QuitAsync();
        Assert.False(a.CancelPending);
        Assert.Equal(ClientState.Paired, b.State);
        await a.DisposeAsync();
        await using var restarted = new CoupleClient(Url, storage);
        await restarted.StartAsync();
        await Until(() => restarted.Online && !restarted.CancelPending);
        Assert.Equal(ClientState.Paired, restarted.State);
    }

    [RelayFact]
    public async Task OfflineStartOverSurvivesRestart()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var a = new CoupleClient(Url, sa);
        await using var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await a.DisposeAsync();
        await using (var offline = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), sa))
        {
            await offline.StartAsync();
            await offline.CancelAsync();
            Assert.NotNull(sa.Data!.CancelToken);
            Assert.Null(sa.Data.PrivateKey);
            await Assert.ThrowsAsync<InvalidOperationException>(() => offline.CreateAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() => offline.JoinAsync("ABC234"));
        }
        await using var restarted = new CoupleClient(Url, sa);
        await restarted.StartAsync();
        await Until(() => !restarted.CancelPending && restarted.Online && b.State == ClientState.Unpaired);
        Assert.Null(sa.Data!.CancelToken);
        await restarted.CreateAsync();
        await Until(() => restarted.Code is not null);
    }
    [RelayFact]
    public async Task StartOverAfterPairUnlinksOfflinePartner()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        await using var a = new CoupleClient(Url, sa);
        var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await b.DisposeAsync();
        await Until(() => !a.PartnerOnline);
        await a.CancelAsync();
        await Until(() => !a.CancelPending && a.State == ClientState.Unpaired);
        await using var restarted = new CoupleClient(Url, sb);
        await restarted.StartAsync();
        await Until(() => restarted.State == ClientState.Unpaired && restarted.Online);
    }
    [RelayFact]
    public async Task PairSendOfflineLatestRestartAndUnlinkOnline()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        await using var a = new CoupleClient(Url, sa);
        var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await a.SkipAboutYouAsync("Alice");
        await b.SkipAboutYouAsync("Bob");
        await a.SendMessageAsync("first");
        await Until(() => b.Received?.Text == "first" && a.Outgoing is null);
        await b.DisposeAsync();
        await Until(() => !a.PartnerOnline);
        await a.SendMessageAsync("older");
        await Until(() => a.Outgoing is null);
        await a.SendMessageAsync("latest");
        await Until(() => a.Outgoing is null);
        await using var restarted = new CoupleClient(Url, sb);
        await restarted.StartAsync();
        await Until(() => restarted.Received?.Text == "latest");
        await restarted.ClearAsync();
        Assert.Null(sb.Data!.Received);
        await restarted.UnlinkAsync();
        await Until(() => a.State == ClientState.Unpaired && restarted.State == ClientState.Unpaired);
    }
    [RelayFact]
    public async Task OfflineUnlinkAndResendAfterRestart()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var a = new CoupleClient(Url, sa);
        var b = new CoupleClient(Url, sb);
        await Pair(a, b);
        await a.SkipAboutYouAsync("Alice");
        await b.SkipAboutYouAsync("Bob");
        await a.DisposeAsync();
        var id = Guid.NewGuid().ToString();
        var d = sa.Data!;
        var own = Convert.FromBase64String(d.PublicKey!);
        var other = Convert.FromBase64String(d.PartnerKey!);
        var key = Crypto.Key(Crypto.Shared(Convert.FromBase64String(d.PrivateKey!), own, other), own, other);
        sa.Data = d with
        {
            Outgoing = new(id, Crypto.Seal(key, own, id, new("resend", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())))
        };
        var restarted = new CoupleClient(Url, sa);
        await restarted.StartAsync();
        await Until(() => b.Received?.Text == "resend" && restarted.Outgoing is null);
        await b.DisposeAsync();
        await Until(() => !restarted.PartnerOnline);
        await restarted.DisposeAsync();
        await using (var offline = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), sa))
        {
            await offline.StartAsync();
            await offline.UnlinkAsync();
            Assert.True(sa.Data!.UnlinkPending);
            Assert.Null(sa.Data.PrivateKey);
            Assert.Null(sa.Data.PartnerKey);
        }
        await using var pending = new CoupleClient(Url, sa);
        await pending.StartAsync();
        await Until(() => pending.State == ClientState.Unpaired && pending.Online);
        Assert.True(pending.Online);
        await using var otherRestarted = new CoupleClient(Url, sb);
        await otherRestarted.StartAsync();
        await Until(() => otherRestarted.State == ClientState.Unpaired && otherRestarted.Online);
        Assert.True(otherRestarted.Online);
    }
    [RelayFact]
    public async Task BadCodeAndCancel()
    {
        await using var a = new CoupleClient(Url, new MemoryStorage());
        await using var b = new CoupleClient(Url, new MemoryStorage());
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);
        await b.JoinAsync("bad");
        await Until(() => b.Error == "bad_code");
        await a.CreateAsync();
        await Until(() => a.Code is not null);
        await b.JoinAsync(a.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        await b.CancelAsync();
        await Until(() => a.State == ClientState.Unpaired && a.Error == "cancelled");
    }
    [RelayFact]
    public async Task PairAndSendLogsMessageIdsWithoutMessageTextTokensOrPairingCode()
    {
        var sa = new MemoryStorage();
        var sb = new MemoryStorage();
        var logA = new MemoryLogger();
        var logB = new MemoryLogger();
        await using var a = new CoupleClient(Url, sa, logA);
        await using var b = new CoupleClient(Url, sb, logB);
        await Pair(a, b);
        var messageText = "private log-check message";
        var pairingCode = a.Code!;
        await a.SendMessageAsync(messageText);
        await Until(() => b.Received?.Text == messageText && logB.Entries.Any(entry => entry.Event == ClientLogEvent.MessageAcknowledged));
        var id = b.Received!.Id;
        await Until(() => logA.Entries.Any(entry => entry.Event == ClientLogEvent.MessageSent && entry.Value == id));

        var entries = logA.Entries.Concat(logB.Entries).ToArray();
        Assert.Contains(entries, entry => entry.Event == ClientLogEvent.MessageSent && entry.Value == id);
        Assert.Contains(entries, entry => entry.Event == ClientLogEvent.MessageReceived && entry.Value == id);
        Assert.Contains(entries, entry => entry.Event == ClientLogEvent.MessageAcknowledged && entry.Value == id);
        var logText = string.Join(Environment.NewLine, entries.Select(entry => $"{entry.Event} {entry.Value} {entry.CloseCode}"));
        Assert.DoesNotContain(messageText, logText, StringComparison.Ordinal);
        Assert.DoesNotContain(sa.Data!.Token!, logText, StringComparison.Ordinal);
        Assert.DoesNotContain(sb.Data!.Token!, logText, StringComparison.Ordinal);
        Assert.DoesNotContain(pairingCode, logText, StringComparison.Ordinal);
    }
}
