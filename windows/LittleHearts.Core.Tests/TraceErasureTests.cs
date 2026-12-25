using LittleHearts.Core;
using Xunit;

public class TraceErasureTests
{
    private sealed class Store : IClientStorage
    {
        public ClientData? Data;
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Data);
        public Task SaveAsync(ClientData data, CancellationToken cancellationToken = default)
        {
            Data = data;
            return Task.CompletedTask;
        }
    }
    private static async Task Until(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!condition())
            await Task.Delay(30, timeout.Token);
    }
    private static async Task Pair(CoupleClient a, CoupleClient b)
    {
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);
        await a.CreateAsync();
        await Until(() => a.Code != null);
        await b.JoinAsync(a.Code!);
        await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
        await a.ConfirmAsync();
        await b.ConfirmAsync();
        await Until(() => a.State == ClientState.Paired && b.State == ClientState.Paired);
        await a.SkipAboutYouAsync("Alice");
        await b.SkipAboutYouAsync("Bob");
        await a.SendMessageAsync("private");
        await Until(() => b.Received != null);
    }
    private static void DeleteDirectory(string path)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
                return;
            }
            catch (IOException) when (attempt < 20) { Thread.Sleep(50); }
        }
    }
    private static readonly string[] Names = ["app.log", "app.log.1", "debug.log", "notification-avatar-test.png", "state.dat.test.tmp"];
    private static readonly string MessageId = "a20482a0-fbd1-46f4-abcd-76b26f765432";
    private static void Seed(string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var name in Names)
            File.WriteAllText(Path.Combine(dir, name), MessageId);
    }
    // A client that is still open may be writing its log while we look at it.
    private static string ReadShared(string path)
    {
        using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        return reader.ReadToEnd();
    }
    private static void Clean(string dir)
    {
        foreach (var name in Names)
        {
            var path = Path.Combine(dir, name);
            if (name == "app.log" && File.Exists(path))
                Assert.DoesNotContain(MessageId, ReadShared(path));
            else
                Assert.False(File.Exists(path), path);
        }
    }
    private static void Saved(Store store, bool pending = false)
    {
        var actual = store.Data!;
        Assert.Equal(new ClientData { Settings = actual.Settings, Token = pending ? actual.Token : null, UnlinkPending = pending }, actual);
        if (pending)
            Assert.NotNull(actual.Token);
    }
    [Fact]
    public void QueuedWriteBeforeEraseIsDiscarded()
    {
        var dir = Path.Combine(Path.GetTempPath(), "littlehearts-traces-" + Guid.NewGuid().ToString("N"));
        try
        {
            Seed(dir);
            var pending = new Queue<Action>();
            var logger = new NonBlockingClientLogger(new RotatingFileClientLogger(Path.Combine(dir, "app.log")), pending.Enqueue);
            logger.Write(new ClientLogEntry(DateTimeOffset.UtcNow, ClientLogEvent.MessageSent, MessageId));
            logger.Erase();
            Assert.Single(pending)();
            Clean(dir);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
    [RelayFact]
    public async Task UnlinkErasesBothSidesIncludingOfflineRecovery()
    {
        var root = Path.Combine(Path.GetTempPath(), "littlehearts-traces-" + Guid.NewGuid().ToString("N"));
        var da = Path.Combine(root, "a");
        var db = Path.Combine(root, "b");
        var sa = new Store();
        var sb = new Store();
        var url = new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
        try
        {
            await using var a = new CoupleClient(url, sa, new RotatingFileClientLogger(Path.Combine(da, "app.log")));
            var b = new CoupleClient(url, sb, new RotatingFileClientLogger(Path.Combine(db, "app.log")));
            await Pair(a, b);
            await b.DisposeAsync();
            await Until(() => !a.PartnerOnline);
            Seed(da);
            Seed(db);
            await a.UnlinkAsync();
            await Until(() => a.State == ClientState.Unpaired && sa.Data?.Token == null);
            Clean(da);
            Saved(sa);
            await using var restarted = new CoupleClient(url, sb, new RotatingFileClientLogger(Path.Combine(db, "app.log")));
            await restarted.StartAsync();
            await Until(() => restarted.State == ClientState.Unpaired && sb.Data?.Token == null);
            Clean(db);
            Saved(sb);
        }
        finally { DeleteDirectory(root); }
    }
    [RelayFact]
    public async Task OfflineUnlinkErasesAndPendingRestartErasesAgain()
    {
        var root = Path.Combine(Path.GetTempPath(), "littlehearts-traces-" + Guid.NewGuid().ToString("N"));
        var da = Path.Combine(root, "a");
        var db = Path.Combine(root, "b");
        var sa = new Store();
        var sb = new Store();
        var url = new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
        try
        {
            var a = new CoupleClient(url, sa, new RotatingFileClientLogger(Path.Combine(da, "app.log")));
            await using var b = new CoupleClient(url, sb, new RotatingFileClientLogger(Path.Combine(db, "app.log")));
            await Pair(a, b);
            await a.DisposeAsync();
            await Until(() => !b.PartnerOnline);
            Seed(da);
            Seed(db);
            await using (var offline = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), sa, new RotatingFileClientLogger(Path.Combine(da, "app.log"))))
            {
                await offline.StartAsync();
                await offline.UnlinkAsync();
                Clean(da);
                Saved(sa, true);
            }
            Seed(da);
            await using var restarted = new CoupleClient(url, sa, new RotatingFileClientLogger(Path.Combine(da, "app.log")));
            await restarted.StartAsync();
            await Until(() => restarted.State == ClientState.Unpaired && sa.Data?.Token == null && b.State == ClientState.Unpaired && sb.Data?.Token == null);
            Clean(da);
            Clean(db);
            Saved(sa);
            Saved(sb);
        }
        finally { DeleteDirectory(root); }
    }
    [RelayFact]
    public async Task OnlineUnlinkErasesBothSides()
    {
        var root = Path.Combine(Path.GetTempPath(), "littlehearts-traces-" + Guid.NewGuid().ToString("N"));
        var da = Path.Combine(root, "a");
        var db = Path.Combine(root, "b");
        var sa = new Store();
        var sb = new Store();
        var url = new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);
        try
        {
            await using var a = new CoupleClient(url, sa, new RotatingFileClientLogger(Path.Combine(da, "app.log")));
            await using var b = new CoupleClient(url, sb, new RotatingFileClientLogger(Path.Combine(db, "app.log")));
            await Pair(a, b);
            Seed(da);
            Seed(db);
            await a.UnlinkAsync();
            await Until(() => a.State == ClientState.Unpaired && b.State == ClientState.Unpaired && sa.Data?.Token == null && sb.Data?.Token == null);
            Clean(da);
            Clean(db);
            Saved(sa);
            Saved(sb);
        }
        finally { DeleteDirectory(root); }
    }
}


