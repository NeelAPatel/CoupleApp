using LittleHearts.Core;
using Microsoft.Win32;
using Xunit;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class UninstallCleanupTests
{
    [Fact]
    public void KeyCopyAloneCountsAsSavedData()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var state = Path.Combine(root, "state.dat");
            Assert.False(UninstallCleanup.HasSavedData(state));
            File.WriteAllText(Path.Combine(root, "keys.dat"), "copy");
            Assert.True(UninstallCleanup.HasSavedData(state));
        }
        finally { Directory.Delete(root, true); }
    }
    [Fact]
    public async Task LockedFileDoesNotPreventDeletingOtherFilesAndFailureIsReported()
    {
        var root = Path.Combine(Path.GetTempPath(), "LittleHeartsTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var locked = Path.Combine(root, "locked");
        try
        {
            using (File.Open(locked, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                File.WriteAllText(Path.Combine(root, "other"), "data");
                await Assert.ThrowsAsync<IOException>(() => UninstallCleanup.DeleteFolderAsync(root, 2, TimeSpan.Zero));
                Assert.False(File.Exists(Path.Combine(root, "other")));
                Assert.True(Directory.Exists(root));
            }
            await UninstallCleanup.DeleteFolderAsync(root);
            Assert.False(Directory.Exists(root));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task RetriesAfterLockIsReleased()
    {
        var root = Path.Combine(Path.GetTempPath(), "LittleHeartsTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var stream = File.Open(Path.Combine(root, "locked"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        try
        {
            var deletion = UninstallCleanup.DeleteFolderAsync(root, 3, TimeSpan.FromMilliseconds(200));
            Assert.True(Directory.Exists(root));
            stream.Dispose();
            await deletion;
            Assert.False(Directory.Exists(root));
        }
        finally { stream.Dispose(); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void DeletesOnlyAppFilesAndMatchingRegistryEntries()
    {
        var name = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var parent = Path.Combine(Path.GetTempPath(), "LittleHeartsTests-" + Guid.NewGuid().ToString("N"));
        var root = Path.Combine(parent, "LittleHearts");
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "default"));
            File.WriteAllText(Path.Combine(root, "default", "state.dat"), "data");
            File.WriteAllText(Path.Combine(root, "default", "keys.dat"), "data");
            File.WriteAllText(Path.Combine(root, "default", "keys.dat.bad"), "data");
            File.WriteAllText(Path.Combine(root, "default", "state.dat.bad"), "data");
            File.WriteAllText(Path.Combine(parent, "other"), "keep");
            using var key = Registry.CurrentUser.CreateSubKey(name, true, RegistryOptions.Volatile);
            foreach (var path in new[] { @"Software\Classes\AppUserModelId", @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" })
            {
                using var ids = key.CreateSubKey(path, true, RegistryOptions.Volatile);
                foreach (var id in new[] { "LittleHearts", "LittleHearts.test", "LittleHeartsX", "Other" })
                    ids.CreateSubKey(id, true, RegistryOptions.Volatile).Dispose();
            }
            using (var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile))
            {
                run.SetValue("LittleHearts", "app");
                run.SetValue("LittleHeartsX", "keep");
            }
            Assert.Contains("LittleHearts.test", UninstallCleanup.FindAppIds(key));
            UninstallCleanup.Remove(root, key);
            Assert.False(Directory.Exists(root));
            Assert.True(File.Exists(Path.Combine(parent, "other")));
            foreach (var path in new[] { @"Software\Classes\AppUserModelId", @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" })
            {
                using var ids = key.OpenSubKey(path)!;
                Assert.Equal(new[] { "LittleHeartsX", "Other" }, ids.GetSubKeyNames().Order().ToArray());
            }
            using var runAfter = key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")!;
            Assert.Null(runAfter.GetValue("LittleHearts"));
            Assert.Equal("keep", runAfter.GetValue("LittleHeartsX"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(name, false);
            if (Directory.Exists(parent))
                Directory.Delete(parent, true);
        }
    }

    [Fact]
    public void DeveloperCleanupLeavesPublicNotificationAndLoginEntriesAlone()
    {
        var name = @"Software\LittleHeartsTests\" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), "LittleHeartsDeveloperTests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            using var key = Registry.CurrentUser.CreateSubKey(name, true, RegistryOptions.Volatile);
            foreach (var path in new[] { @"Software\Classes\AppUserModelId", @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" })
            {
                using var ids = key.CreateSubKey(path, true, RegistryOptions.Volatile);
                foreach (var id in new[] { "LittleHearts", "LittleHearts.profile", "LittleHeartsDeveloper", "LittleHeartsDeveloper.profile" })
                    ids.CreateSubKey(id, true, RegistryOptions.Volatile).Dispose();
            }
            using (var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile))
            {
                run.SetValue("LittleHearts", "public app");
                run.SetValue("LittleHeartsDeveloper", "developer app");
            }

            Assert.Equal(new[] { "LittleHeartsDeveloper", "LittleHeartsDeveloper.profile" },
                UninstallCleanup.FindAppIds(key, "LittleHeartsDeveloper").Order().ToArray());
            UninstallCleanup.Remove(root, key, "LittleHeartsDeveloper", "LittleHeartsDeveloper");

            foreach (var path in new[] { @"Software\Classes\AppUserModelId", @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" })
            {
                using var ids = key.OpenSubKey(path)!;
                Assert.Equal(new[] { "LittleHearts", "LittleHearts.profile" }, ids.GetSubKeyNames().Order().ToArray());
            }
            using var runAfter = key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")!;
            Assert.Equal("public app", runAfter.GetValue("LittleHearts"));
            Assert.Null(runAfter.GetValue("LittleHeartsDeveloper"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(name, false);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}



