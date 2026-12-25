using Microsoft.Win32;

namespace LittleHearts.Core;

/// <summary>Removes local installation data beneath caller-supplied roots.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class UninstallCleanup
{
    private static readonly string[] AppIdParents =
    [
        @"Software\Classes\AppUserModelId",
        @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
    ];

    public static bool IsAppId(string name) =>
        name.Equals("LittleHearts", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("LittleHearts.", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> FindAppIds(RegistryKey registryBase)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "LittleHearts" };
        foreach (var parent in AppIdParents)
        {
            using var key = registryBase.OpenSubKey(parent);
            if (key is null) continue;
            foreach (var name in key.GetSubKeyNames())
                if (IsAppId(name)) ids.Add(name);
        }
        return ids.ToArray();
    }

    public static void Remove(string rootFolder, RegistryKey registryBase) =>
        RemoveAsync(rootFolder, registryBase).GetAwaiter().GetResult();

    public static async Task RemoveAsync(string rootFolder, RegistryKey registryBase)
    {
        try { await DeleteFolderAsync(rootFolder); }
        finally { RemoveRegistry(registryBase); }
    }

    public static async Task DeleteFolderAsync(string rootFolder, int attempts = 3, TimeSpan? retryDelay = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempts);
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            DeleteContents(rootFolder);
            if (!Directory.Exists(rootFolder)) return;
            if (attempt + 1 < attempts) await Task.Delay(retryDelay ?? TimeSpan.FromMilliseconds(200));
        }
        if (Directory.Exists(rootFolder)) throw new IOException($"Could not remove directory: {rootFolder}");
    }

    private static void DeleteContents(string directory)
    {
        try
        {
            if (!Directory.Exists(directory)) return;
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                try
                {
                    var attributes = File.GetAttributes(entry);
                    if ((attributes & FileAttributes.Directory) != 0 && (attributes & FileAttributes.ReparsePoint) == 0)
                        DeleteContents(entry);
                    else if ((attributes & FileAttributes.Directory) != 0)
                        Directory.Delete(entry);
                    else
                        File.Delete(entry);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            try { Directory.Delete(directory); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static void RemoveRegistry(RegistryKey registryBase)
    {
        foreach (var parent in AppIdParents)
        {
            using var key = registryBase.OpenSubKey(parent, writable: true);
            if (key is null) continue;
            foreach (var name in key.GetSubKeyNames())
                if (IsAppId(name)) key.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
        }
        using var run = registryBase.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        run?.DeleteValue("LittleHearts", throwOnMissingValue: false);
    }
}

