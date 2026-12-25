using LittleHearts.Core;
using Xunit;

/// <summary>
/// Old version pairs, new version opens the same files and must still be paired.
/// .github/scripts/upgrade-test.sh copies this file into each release's source and into the current source,
/// so it may only use what every released version already has.
/// </summary>
public class UpgradeTests
{
    [Fact]
    public async Task PairingSurvivesUpgrade()
    {
        var root = Environment.GetEnvironmentVariable("LITTLEHEARTS_UPGRADE_DIR");
        var phase = Environment.GetEnvironmentVariable("LITTLEHEARTS_UPGRADE_PHASE");
        Assert.True(phase is "old" or "new" && !string.IsNullOrEmpty(root), "Run .github/scripts/upgrade-test.sh");
        var relay = new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);

        await using var a = new CoupleClient(relay, Storage(root!, "a"));
        await using var b = new CoupleClient(relay, Storage(root!, "b"));
        await a.StartAsync();
        await b.StartAsync();
        await Until(() => a.Online && b.Online);

        if (phase == "old")
        {
            await a.CreateAsync();
            await Until(() => a.Code is not null);
            await b.JoinAsync(a.Code!);
            await Until(() => a.State == ClientState.Comparing && b.State == ClientState.Comparing);
            await a.ConfirmAsync();
            await b.ConfirmAsync();
            await Until(() => a.State == ClientState.Paired && b.State == ClientState.Paired);
            await a.SkipAboutYouAsync("Alice");
            await b.SkipAboutYouAsync("Bob");
            await a.SendMessageAsync("before upgrade");
            await Until(() => b.Received?.Text == "before upgrade");
        }
        else
        {
            Assert.Equal(ClientState.Paired, a.State);
            Assert.Equal(ClientState.Paired, b.State);
            Assert.Equal("before upgrade", b.Received?.Text);
            await a.SendMessageAsync("after upgrade");
            await Until(() => b.Received?.Text == "after upgrade");
            await b.SendMessageAsync("reply");
            await Until(() => a.Received?.Text == "reply");
        }
    }

    // Plain bytes instead of Windows encryption: the test is about the saved format.
    private static AtomicFileStorage Storage(string root, string side)
    {
        var folder = Path.Combine(root, side);
        Directory.CreateDirectory(folder);
        return new(Path.Combine(folder, "state.dat"), bytes => bytes, bytes => bytes);
    }

    private static async Task Until(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!condition()) await Task.Delay(30, timeout.Token);
    }
}
