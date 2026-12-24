using LittleHearts.Core;
using Microsoft.Win32;
using Xunit;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class UninstallCleanupTests
{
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
            File.WriteAllText(Path.Combine(parent, "other"), "keep");
            using var key = Registry.CurrentUser.CreateSubKey(name, true, RegistryOptions.Volatile);
            foreach (var path in new[] { @"Software\Classes\AppUserModelId", @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" })
            {
                using var ids = key.CreateSubKey(path, true, RegistryOptions.Volatile);
                foreach (var id in new[] { "LittleHearts", "LittleHearts.test", "LittleHeartsX", "Other" })
                    ids.CreateSubKey(id, true, RegistryOptions.Volatile).Dispose();
            }
            using (var run = key.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true, RegistryOptions.Volatile))
            { run.SetValue("LittleHearts", "app"); run.SetValue("LittleHeartsX", "keep"); }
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
            if (Directory.Exists(parent)) Directory.Delete(parent, true);
        }
    }
}



