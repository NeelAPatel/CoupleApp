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

    public static ClientData? TrimForReinstall(ClientData? data)
    {
        if (data is null) return null;
        // Keys and token matter only once this side confirmed, or while an unlink is still to be sent.
        var linked = data.Token is not null && (data.Confirmed || data.UnlinkPending);
        return new ClientData {
            PrivateKey = linked ? data.PrivateKey : null, PublicKey = linked ? data.PublicKey : null, PartnerKey = linked ? data.PartnerKey : null,
            Token = linked ? data.Token : null, CancelToken = data.CancelToken, SupportId = data.SupportId,
            Creator = data.Creator, Confirmed = data.Confirmed, PairingUnfinished = data.PairingUnfinished, UnlinkPending = data.UnlinkPending,
            KeptForReinstall = linked && !data.UnlinkPending,
            OwnName = data.OwnName, AboutYouCompleted = data.AboutYouCompleted, Settings = data.Settings,
            LastReceivedId = data.LastReceivedId, LastReceivedAt = data.LastReceivedAt
        };
    }

    public static async Task KeepAsync(string rootFolder, RegistryKey registryBase, IClientStorage storage)
    {
        var keep = false;
        var keepKeys = false;
        try
        {
            var trimmed = TrimForReinstall(await storage.LoadAsync());
            if (trimmed is not null)
            {
                keepKeys = trimmed.KeptForReinstall && trimmed.PrivateKey is not null && trimmed.PublicKey is not null && trimmed.PartnerKey is not null;
                if (!keepKeys && storage is IKeyCopyStorage copies) await copies.DeleteKeyCopiesAsync();
                await storage.SaveAsync(trimmed);
                keep = true;
            }
        }
        catch (Exception) { keep = false; }
        try
        {
            if (!keep) await DeleteFolderAsync(rootFolder);
            else DeleteExcept(rootFolder, Path.GetFullPath(Path.Combine(rootFolder, "default", "state.dat")), keepKeys ? Path.GetFullPath(Path.Combine(rootFolder, "default", "keys.dat")) : null);
        }
        finally { RemoveRegistry(registryBase); }
    }

    private static void DeleteExcept(string directory, string preserved, string? preservedKeys)
    {
        if (!Directory.Exists(directory)) return;
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            if (string.Equals(Path.GetFullPath(entry), preserved, StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFullPath(entry), preservedKeys, StringComparison.OrdinalIgnoreCase)) continue;
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.Directory) != 0 && (attributes & FileAttributes.ReparsePoint) == 0)
            {
                DeleteExcept(entry, preserved, preservedKeys);
                if (!Directory.EnumerateFileSystemEntries(entry).Any()) Directory.Delete(entry);
            }
            else if ((attributes & FileAttributes.Directory) != 0) Directory.Delete(entry);
            else File.Delete(entry);
        }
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

