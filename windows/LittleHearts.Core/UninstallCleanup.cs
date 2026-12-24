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

    public static void Remove(string rootFolder, RegistryKey registryBase)
    {
        if (Directory.Exists(rootFolder)) Directory.Delete(rootFolder, recursive: true);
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

