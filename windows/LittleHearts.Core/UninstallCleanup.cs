using Microsoft.Win32;

namespace LittleHearts.Core;

public sealed class KeepFilesException(IReadOnlyList<string> paths) : IOException("Could not keep saved data.")
{
    public IReadOnlyList<string> Paths { get; } = paths;
}

/// <summary>Removes local installation data beneath caller-supplied roots.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class UninstallCleanup
{
    private static readonly string[] AppIdParents =
    [
        @"Software\Classes\AppUserModelId",
        @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
    ];

    public static bool IsAppId(string name, string appIdBase = "LittleHearts") =>
        name.Equals(appIdBase, StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith(appIdBase + ".", StringComparison.OrdinalIgnoreCase);

    public static bool HasSavedData(string statePath) => File.Exists(statePath) || File.Exists(Path.Combine(Path.GetDirectoryName(statePath)!, "keys.dat"));

    public static IReadOnlyList<string> FindAppIds(RegistryKey registryBase, string appIdBase = "LittleHearts")
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { appIdBase };
        foreach (var parent in AppIdParents)
        {
            using var key = registryBase.OpenSubKey(parent);
            if (key is null)
                continue;
            foreach (var name in key.GetSubKeyNames())
                if (IsAppId(name, appIdBase))
                    ids.Add(name);
        }
        return ids.ToArray();
    }

    public static void Remove(string rootFolder, RegistryKey registryBase, string appIdBase = "LittleHearts", string loginEntryName = "LittleHearts") =>
        RemoveAsync(rootFolder, registryBase, appIdBase, loginEntryName).GetAwaiter().GetResult();

    public static async Task RemoveAsync(string rootFolder, RegistryKey registryBase, string appIdBase = "LittleHearts", string loginEntryName = "LittleHearts")
    {
        try
        {
            await DeleteFolderAsync(rootFolder);
        }
        finally { RemoveRegistry(registryBase, appIdBase, loginEntryName); }
    }

    public static ClientData? TrimForReinstall(ClientData? data)
    {
        if (data is null)
            return null;
        // Keys and token matter only once this side confirmed, or while an unlink is still to be sent.
        var linked = data.Token is not null && (data.Confirmed || data.UnlinkPending);
        return new ClientData
        {
            PrivateKey = linked ? data.PrivateKey : null,
            PublicKey = linked ? data.PublicKey : null,
            PartnerKey = linked ? data.PartnerKey : null,
            Token = linked ? data.Token : null,
            CancelToken = data.CancelToken,
            SupportId = data.SupportId,
            Creator = data.Creator,
            Confirmed = data.Confirmed,
            PairingUnfinished = data.PairingUnfinished,
            UnlinkPending = data.UnlinkPending,
            KeptForReinstall = linked && !data.UnlinkPending,
            OwnName = data.OwnName,
            AboutYouCompleted = data.AboutYouCompleted,
            Settings = data.Settings,
            LastReceivedId = data.LastReceivedId,
            LastReceivedAt = data.LastReceivedAt
        };
    }

    public static async Task KeepAsync(string rootFolder, RegistryKey registryBase, IClientStorage storage, string profile = "default", string appIdBase = "LittleHearts", string loginEntryName = "LittleHearts")
    {
        var failures = new List<string>();
        if (Directory.Exists(rootFolder))
        {
            foreach (var file in Directory.EnumerateFiles(rootFolder, "*", SearchOption.AllDirectories))
            {
                try
                {
                    using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { failures.Add(Path.GetFullPath(file)); }
            }
        }
        if (failures.Count > 0)
            throw new KeepFilesException(failures);
        var trimmed = TrimForReinstall(await storage.LoadAsync());
        var statePath = Path.Combine(rootFolder, profile, "state.dat");
        var keyPath = Path.Combine(rootFolder, profile, "keys.dat");
        if (trimmed is null && HasSavedData(statePath))
            throw new KeepFilesException(new[] { statePath, keyPath }.Where(File.Exists).Select(Path.GetFullPath).ToArray());
        var keepKeys = trimmed is not null && trimmed.KeptForReinstall && trimmed.PrivateKey is not null && trimmed.PublicKey is not null && trimmed.PartnerKey is not null;
        if (trimmed is not null)
        {
            await storage.SaveAsync(trimmed);
            DeleteExcept(rootFolder, Path.GetFullPath(Path.Combine(rootFolder, profile, "state.dat")), keepKeys ? Path.GetFullPath(Path.Combine(rootFolder, profile, "keys.dat")) : null);
        }
        else
            await DeleteFolderAsync(rootFolder);
        RemoveRegistry(registryBase, appIdBase, loginEntryName, keepLogin: true);
    }

    private static void DeleteExcept(string directory, string preserved, string? preservedKeys)
    {
        if (!Directory.Exists(directory))
            return;
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            if (string.Equals(Path.GetFullPath(entry), preserved, StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFullPath(entry), preservedKeys, StringComparison.OrdinalIgnoreCase))
                continue;
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.Directory) != 0 && (attributes & FileAttributes.ReparsePoint) == 0)
            {
                DeleteExcept(entry, preserved, preservedKeys);
                if (!Directory.EnumerateFileSystemEntries(entry).Any())
                    Directory.Delete(entry);
            }
            else if ((attributes & FileAttributes.Directory) != 0)
                Directory.Delete(entry);
            else
                File.Delete(entry);
        }
    }

    public static async Task DeleteFolderAsync(string rootFolder, int attempts = 3, TimeSpan? retryDelay = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempts);
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            DeleteContents(rootFolder);
            if (!Directory.Exists(rootFolder))
                return;
            if (attempt + 1 < attempts)
                await Task.Delay(retryDelay ?? TimeSpan.FromMilliseconds(200));
        }
        if (Directory.Exists(rootFolder))
            throw new IOException($"Could not remove directory: {rootFolder}");
    }

    private static void DeleteContents(string directory)
    {
        try
        {
            if (!Directory.Exists(directory))
                return;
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
            try
            {
                Directory.Delete(directory);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static void RemoveRegistry(RegistryKey registryBase, string appIdBase, string loginEntryName, bool keepLogin = false)
    {
        foreach (var parent in AppIdParents)
        {
            using var key = registryBase.OpenSubKey(parent, writable: true);
            if (key is null)
                continue;
            foreach (var name in key.GetSubKeyNames())
                if (IsAppId(name, appIdBase))
                    key.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
        }
        if (keepLogin)
            return;
        using var run = registryBase.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        run?.DeleteValue(loginEntryName, throwOnMissingValue: false);
    }
}

