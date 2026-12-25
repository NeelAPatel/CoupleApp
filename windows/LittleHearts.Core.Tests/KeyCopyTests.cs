using LittleHearts.Core;
using Xunit;

public class KeyCopyTests
{
    private static readonly ClientData Linked = new() { PrivateKey = "private", PublicKey = "public", PartnerKey = "partner", Token = "token", Confirmed = true, OwnName = "name" };
    private static byte[] Identity(byte[] bytes) => bytes;

    [Fact]
    public async Task RejectedRestoredCopyIsDeleted()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            File.Delete(path);
            await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), store);
            await client.StartAsync();
            Assert.Equal(ClientState.Paired, client.State);
            Assert.True(File.Exists(Path.Combine(dir, "keys.dat")));
            await (Task)typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(client, ["{\"type\":\"unlinked\"}"])!;
            Assert.Equal(ClientState.Unpaired, client.State);
            Assert.Null((await store.LoadAsync())!.Token);
            Assert.False(File.Exists(Path.Combine(dir, "keys.dat")));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task PairingCheckIsConservativeAndDoesNotChangeFiles()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            Assert.False(await store.MayHavePairingAsync());
            await store.SaveAsync(new ClientData { OwnName = "name" });
            Assert.False(await store.MayHavePairingAsync());
            await store.SaveAsync(Linked);
            Assert.True(await store.MayHavePairingAsync());
            File.Delete(path);
            Assert.True(await store.MayHavePairingAsync());
            Assert.False(File.Exists(path));
            File.Delete(Path.Combine(dir, "keys.dat"));
            await File.WriteAllTextAsync(path, "broken");
            Assert.True(await store.MayHavePairingAsync());
            Assert.Equal("broken", await File.ReadAllTextAsync(path));
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.True(await store.MayHavePairingAsync());
            File.Delete(path);
            await File.WriteAllTextAsync(path + ".bad", "old");
            Assert.True(await store.MayHavePairingAsync());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task LockedOldCopyDoesNotPreventLoadingOrDeleteOtherCopies()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(new ClientData());
            var copy = Path.Combine(dir, "keys.dat");
            var bad = path + ".bad";
            await File.WriteAllTextAsync(copy, "old");
            await File.WriteAllTextAsync(bad, "old");
            var messages = new List<string>();
            store.Diagnostic = messages.Add;
            using (File.Open(copy, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.NotNull(await store.LoadAsync());
            Assert.True(File.Exists(copy));
            Assert.True(File.Exists(bad));
            Assert.Contains(messages, message => message.Contains("cleanup failed"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task UnpairedStateRemovesOldCopiesButPendingPairingKeepsThem()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            await store.SaveAsync(new ClientData { PairingUnfinished = true });
            await store.LoadAsync();
            Assert.True(File.Exists(Path.Combine(dir, "keys.dat")));
            await store.SaveAsync(new ClientData());
            await File.WriteAllTextAsync(path + ".bad", "old");
            await store.LoadAsync();
            Assert.False(File.Exists(Path.Combine(dir, "keys.dat")));
            Assert.False(File.Exists(path + ".bad"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task IncompletePairingDoesNotCreateCopy(bool confirmed, bool unfinished, bool unlinkPending)
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var store = new AtomicFileStorage(Path.Combine(dir, "state.dat"), Identity, Identity);
            await store.SaveAsync(Linked with
            {
                Confirmed = confirmed,
                PairingUnfinished = unfinished,
                UnlinkPending = unlinkPending
            });
            Assert.False(File.Exists(Path.Combine(dir, "keys.dat")));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("broken")]
    [InlineData("[]")]
    [InlineData("{\"Token\":42}")]
    public async Task RestoresMissingOrDamagedState(string? damaged)
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            if (damaged is null)
                File.Delete(path);
            else
                await File.WriteAllTextAsync(path, damaged);
            var restored = await store.LoadAsync();
            Assert.Equal(Linked.Token, restored!.Token);
            Assert.Null(restored.OwnName);
            await store.SaveAsync(restored);
            Assert.Equal(damaged is not null, File.Exists(path + ".bad"));
            if (damaged is not null)
                Assert.Equal(damaged, await File.ReadAllTextAsync(path + ".bad"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task FirstLoadCopiesExistingPairAndDoesNotRewriteUnchangedCopy()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            Directory.CreateDirectory(dir);
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(Linked));
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.LoadAsync();
            var keys = Path.Combine(dir, "keys.dat");
            Assert.True(File.Exists(keys));
            File.SetLastWriteTimeUtc(keys, DateTime.UtcNow.AddDays(-1));
            var stamp = File.GetLastWriteTimeUtc(keys);
            await store.SaveAsync(Linked with
            {
                OwnName = "different"
            });
            Assert.Equal(stamp, File.GetLastWriteTimeUtc(keys));
            Assert.DoesNotContain("OwnName", await File.ReadAllTextAsync(keys));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task BadCopyIsQuarantinedAndBothBadStartUnpaired()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            Directory.CreateDirectory(dir);
            var keys = Path.Combine(dir, "keys.dat");
            await File.WriteAllTextAsync(path, "bad state");
            await File.WriteAllTextAsync(keys, "bad keys");
            var store = new AtomicFileStorage(path, Identity, Identity);
            Assert.Null(await store.LoadAsync());
            await store.SaveAsync(Linked);
            Assert.Equal("bad state", await File.ReadAllTextAsync(path + ".bad"));
            Assert.Equal("bad keys", await File.ReadAllTextAsync(keys + ".bad"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task LockedCopyCannotBeUsedForRecovery()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            await File.WriteAllTextAsync(path, "broken");
            var keys = Path.Combine(dir, "keys.dat");
            using (File.Open(keys, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                await Assert.ThrowsAnyAsync<IOException>(() => store.LoadAsync());
            Assert.Equal("broken", await File.ReadAllTextAsync(path));
            Assert.False(File.Exists(path + ".bad"));
            Assert.True(File.Exists(keys));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnlinkDeletesCopyAndQuarantinedFiles(bool server)
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "state.dat");
        try
        {
            var store = new AtomicFileStorage(path, Identity, Identity);
            await store.SaveAsync(Linked);
            await File.WriteAllTextAsync(path + ".bad", "old");
            await File.WriteAllTextAsync(Path.Combine(dir, "keys.dat.bad"), "old");
            await using var client = new CoupleClient(new Uri("ws://127.0.0.1:1/ws"), store);
            await client.StartAsync();
            if (server)
                await (Task)typeof(CoupleClient).GetMethod("OnFrame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(client, ["{\"type\":\"unlinked\"}"])!;
            else
                await client.UnlinkAsync();
            Assert.False(File.Exists(Path.Combine(dir, "keys.dat")));
            Assert.False(File.Exists(path + ".bad"));
            Assert.False(File.Exists(Path.Combine(dir, "keys.dat.bad")));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
