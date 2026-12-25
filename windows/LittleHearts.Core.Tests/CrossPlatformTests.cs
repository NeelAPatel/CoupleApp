using LittleHearts.Core;
using Xunit;

public sealed class CrossPlatformFactAttribute : FactAttribute
{
    public CrossPlatformFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LITTLEHEARTS_CROSS_DIR")))
            Skip = "Run .github/scripts/cross-platform.sh";
    }
}

/// <summary>
/// The Windows half of the Mac-to-Windows test. The Mac half is CrossPlatformTests.swift.
/// .github/scripts/cross-platform.sh runs both at once; they meet through files in LITTLEHEARTS_CROSS_DIR.
/// </summary>
public class CrossPlatformTests
{
    [CrossPlatformFact]
    public Task MacCreatesAndWindowsJoins() => Run("mac-creates", creates: false);

    [CrossPlatformFact]
    public Task WindowsCreatesAndMacJoins() => Run("windows-creates", creates: true);

    private sealed class MemoryStorage : IClientStorage
    {
        private ClientData? data;
        public Task<ClientData?> LoadAsync(CancellationToken ct = default) => Task.FromResult(data);
        public Task SaveAsync(ClientData value, CancellationToken ct = default)
        {
            data = value;
            return Task.CompletedTask;
        }
    }

    private static async Task Run(string round, bool creates)
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable("LITTLEHEARTS_CROSS_DIR")!, round);
        Directory.CreateDirectory(folder);
        var relay = new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_RELAY")!);

        await using var client = new CoupleClient(relay, new MemoryStorage());
        await client.StartAsync();
        await Until("relay", () => client.Online);

        if (creates)
        {
            await client.CreateAsync();
            await Until("pairing code", () => client.Code is not null);
            Write(folder, "code", client.Code!);
        }
        else
        {
            await client.JoinAsync(await Read(folder, "code"));
        }

        await Until("check emoji", () => client.State == ClientState.Comparing);
        var emoji = string.Join(' ', client.Emoji);
        Write(folder, "windows-emoji", emoji);
        Assert.Equal(await Read(folder, "mac-emoji"), emoji);
        await client.ConfirmAsync();
        await Until("pairing", () => client.State == ClientState.Paired);

        await client.CompleteAboutYouAsync("Renée Windows", "🐰");
        await Until("Mac profile", () => client.PartnerName == "Zoë Mac" && client.PartnerOwnAvatar == "🐱");

        await client.SendMessageAsync("Hello from Windows ❤️ é");
        await Until("message from Mac", () => client.Received?.Text == "Hello from Mac ❤️ é");
        await Until("delivery to the relay", () => client.Outgoing is null);
        Write(folder, "windows-done", "done");
        await Read(folder, "mac-done");

        if (creates)
            await client.UnlinkAsync();
        await Until("unlink", () => client.State == ClientState.Unpaired);
    }

    private static void Write(string folder, string name, string text)
    {
        var temporary = Path.Combine(folder, name + ".tmp-windows");
        File.WriteAllText(temporary, text);
        File.Move(temporary, Path.Combine(folder, name), overwrite: true);
    }

    private static async Task<string> Read(string folder, string name)
    {
        var file = Path.Combine(folder, name);
        await Until($"{name} from the Mac test", () => File.Exists(file));
        return await File.ReadAllTextAsync(file);
    }

    private static async Task Until(string what, Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"Timed out waiting for {what}");
            await Task.Delay(50);
        }
    }
}
