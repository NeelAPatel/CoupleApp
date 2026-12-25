using LittleHearts.Core;
using Microsoft.Win32;
using Xunit;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class KeepPairingTests
{
    private static ClientData Linked => new()
    {
        PrivateKey = "private",
        PublicKey = "public",
        PartnerKey = "partner",
        Token = "token",
        Confirmed = true,
        OwnName = "Me",
        AboutYouCompleted = true,
        Settings = new(Theme: AppTheme.Dark),
        LastReceivedId = "id",
        LastReceivedAt = 3,
        Received = new("id", "secret", 3),
        LastSent = new("out", "secret", 4, SendStatus.Sent),
        Outgoing = new("out", "box"),
        PartnerName = "Partner",
        PartnerAvatar = "A",
        PartnerAvatarOverride = "B",
        PartnerProfileAt = 4,
        Profile = new("Nickname")
    };
    private static byte[] Identity(byte[] data) => data;

    [Fact]
    public async Task FullUninstallRemovesRunValue()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(root);
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            using var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile);
            run.SetValue("LittleHearts", "app");
            run.SetValue("OtherApp", "other");
            await UninstallCleanup.RemoveAsync(root, key);
            Assert.Null(run.GetValue("LittleHearts"));
            Assert.Equal("other", run.GetValue("OtherApp"));
            Assert.False(Directory.Exists(root));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    private sealed class MemoryStorage(ClientData data) : IClientStorage
    {
        public ClientData Data = data;
        public Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult<ClientData?>(Data);
        public Task SaveAsync(ClientData value, CancellationToken cancellationToken = default)
        {
            Data = value;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task KeptPairStartsPairedAndUnlinkedResponseStartsFresh()
    {
        var storage = new MemoryStorage(UninstallCleanup.TrimForReinstall(Linked)!);
        await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), storage);
        await client.StartAsync();
        Assert.Equal(ClientState.Paired, client.State);
        var handler = typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await (Task)handler.Invoke(client, ["{\"type\":\"unlinked\"}"])!;
        Assert.Equal(ClientState.Unpaired, client.State);
        Assert.Null(storage.Data.Token);
        Assert.Null(storage.Data.OwnName);
        Assert.Equal(AppTheme.System, storage.Data.Settings!.Theme);
    }

    [Fact]
    public void TrimKeepsOnlyPairingAndOwnData()
    {
        var value = UninstallCleanup.TrimForReinstall(Linked)!;
        Assert.Equal("token", value.Token);
        Assert.Equal("Me", value.OwnName);
        Assert.Equal(AppTheme.Dark, value.Settings!.Theme);
        Assert.Equal("id", value.LastReceivedId);
        Assert.Null(value.Received);
        Assert.Null(value.LastSent);
        Assert.Null(value.Outgoing);
        Assert.Null(value.PartnerName);
        Assert.Null(value.PartnerAvatar);
        Assert.Null(value.PartnerAvatarOverride);
        Assert.Null(value.PartnerProfileAt);
        Assert.Null(value.Profile);
        Assert.Null(UninstallCleanup.TrimForReinstall(null));
        var unpaired = UninstallCleanup.TrimForReinstall(Linked with
        {
            Confirmed = false
        })!;
        Assert.Null(unpaired.Token);
        Assert.Null(unpaired.PrivateKey);
        Assert.False(unpaired.KeptForReinstall);
        Assert.Equal("Me", unpaired.OwnName);
        var pending = UninstallCleanup.TrimForReinstall(new ClientData { Token = "token", UnlinkPending = true })!;
        Assert.Equal("token", pending.Token);
        Assert.True(pending.UnlinkPending);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CleanupKeepsTrimmedStateOrRecoversCopy(bool readable)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        try
        {
            var path = Path.Combine(root, "default", "state.dat");
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            File.WriteAllText(Path.Combine(root, "default", "keys.dat.bad"), "old");
            File.WriteAllText(path + ".bad", "old");
            if (!readable)
                File.WriteAllText(path, "not json");
            Directory.CreateDirectory(Path.Combine(root, "other"));
            File.WriteAllText(Path.Combine(root, "other", "cache"), "secret");
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            using (var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile))
                run.SetValue("LittleHearts", "app");
            await UninstallCleanup.KeepAsync(root, key, store);
            Assert.True(File.Exists(path));
            Assert.True(File.Exists(Path.Combine(root, "default", "keys.dat")));
            Assert.False(Directory.Exists(Path.Combine(root, "other")));
            Assert.False(File.Exists(path + ".bad"));
            Assert.False(File.Exists(Path.Combine(root, "default", "keys.dat.bad")));
            Assert.Null((await store.LoadAsync())!.Received);
            using var after = key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            Assert.Equal("app", after!.GetValue("LittleHearts"));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task KeepPairingPreservesStartAtLoginOffChoice()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, "default", "state.dat");
        try
        {
            var data = Linked with
            {
                Settings = Linked.Settings! with
                {
                    StartAtLogin = false
                }
            };
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(data);
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            await UninstallCleanup.KeepAsync(root, key, store);
            Assert.False((await store.LoadAsync())!.Settings!.StartAtLogin);
            using var run = key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            Assert.Null(run?.GetValue("LittleHearts"));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task NeverPairedLogIsRemovedWhenKeeping()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, "default", "state.dat");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(path)!, "app.log"), "log");
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            await UninstallCleanup.KeepAsync(root, key, new AtomicFileStorage(path, Identity, Identity));
            Assert.False(Directory.Exists(root));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task KeepReportsAllLockedFilesOnly()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, "default", "state.dat");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var first = Path.Combine(root, "first.log");
            var second = Path.Combine(root, "second.log");
            await File.WriteAllTextAsync(first, "one");
            await File.WriteAllTextAsync(second, "two");
            await File.WriteAllTextAsync(Path.Combine(root, "free.log"), "free");
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            using var one = File.Open(first, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            using var two = File.Open(second, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            var error = await Assert.ThrowsAsync<KeepFilesException>(() => UninstallCleanup.KeepAsync(root, key, new AtomicFileStorage(path, Identity, Identity)));
            Assert.Equal(new[] { first, second }.OrderBy(x => x), error.Paths.OrderBy(x => x));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task FailedKeepDoesNotEraseFilesOrRegistry()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, "default", "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            using var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile);
            run.SetValue("LittleHearts", "app");
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                await Assert.ThrowsAsync<KeepFilesException>(() => UninstallCleanup.KeepAsync(root, key, store));
            Assert.True(File.Exists(path));
            Assert.True(File.Exists(Path.Combine(root, "default", "keys.dat")));
            Assert.Equal("app", run.GetValue("LittleHearts"));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task DamagedStateWithoutCopyKeepsFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var keyName = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(root, "default", "state.dat");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, "{}");
            var extra = Path.Combine(root, "extra.dat");
            await File.WriteAllTextAsync(extra, "keep");
            using var key = Registry.CurrentUser.CreateSubKey(keyName, true, RegistryOptions.Volatile);
            await Assert.ThrowsAsync<KeepFilesException>(() => UninstallCleanup.KeepAsync(root, key, new AtomicFileStorage(path, Identity, Identity)));
            Assert.Equal("{}", await File.ReadAllTextAsync(path));
            Assert.Equal("keep", await File.ReadAllTextAsync(extra));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyName, false); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task BadSettingsDoNotResetOtherSettingsAndLockedReadDoesNotWipe()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "state.dat");
        try
        {
            await File.WriteAllTextAsync(path, "{\"PrivateKey\":null,\"PublicKey\":null,\"PartnerKey\":null,\"Token\":null,\"Confirmed\":false,\"Settings\":{\"Theme\":999,\"StartAtLogin\":false,\"Notifications\":\"bad\"}}");
            var store = new AtomicFileStorage(path, Identity, Identity);
            var data = await store.LoadAsync();
            Assert.Equal(AppTheme.System, data!.Settings!.Theme);
            Assert.False(data.Settings.StartAtLogin);
            Assert.True(data.Settings.Notifications);
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                await Assert.ThrowsAnyAsync<IOException>(() => store.LoadAsync());
            Assert.True(File.Exists(path));
        }
        finally { Directory.Delete(root, true); }
    }
}
