namespace LittleHearts.Core;

public sealed record WindowsBuildIdentity(
    string DisplayName,
    string InstallerAppId,
    string UninstallEntryName,
    string InstallFolder,
    string ExecutableName,
    string DataRoot,
    string MutexPrefix,
    string QuitEventPrefix,
    string ActivationEventPrefix,
    string LoginEntryName,
    string NotificationIdBase,
    string WidBarPackageName,
    string WidBarPublisher,
    string WidBarPublisherDisplayName,
    string WidBarExtensionName,
    string WidBarExtensionId,
    string WidBarProcessName,
    string WidBarPluginId,
    string RelayUrl)
{
#if LITTLEHEARTS_INSTALLED_BUILD
    public const bool UsesInstalledBehavior = true;
#else
    public const bool UsesInstalledBehavior = false;
#endif

    public static WindowsBuildIdentity Public
    {
        get;
    } = new(
        "Little Hearts",
        "{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}",
        "{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}_is1",
        "LittleHearts",
        "LittleHearts.exe",
        "LittleHearts",
        "LittleHearts",
        "LittleHearts-quit",
        "LittleHearts-activate",
        "LittleHearts",
        "LittleHearts",
        "LittleHearts.WidBarWidget",
        "CN=Developer",
        "Developer",
        "com.widbar.widget",
        "widget",
        "WidBarWidget1.ExtensionApp",
        "com.littlehearts.widget",
        "wss://littlehearts-relay.neobuilds.workers.dev/ws");

    public static WindowsBuildIdentity Developer
    {
        get;
    } = new(
        "Little Hearts Developer",
        "{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}",
        "{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}_is1",
        "LittleHeartsDeveloper",
        "LittleHeartsDeveloper.exe",
        "LittleHeartsDeveloper",
        "LittleHeartsDeveloper",
        "LittleHeartsDeveloper-quit",
        "LittleHeartsDeveloper-activate",
        "LittleHeartsDeveloper",
        "LittleHeartsDeveloper",
        "LittleHeartsDeveloper.WidBarWidget",
        "CN=Little Hearts Developer",
        "Little Hearts Developer",
        "com.widbar.developer.widget",
        "widget-developer",
        "LittleHeartsDeveloper.WidBar",
        "com.littlehearts.developer.widget",
        "wss://littlehearts-relay-test.neobuilds.workers.dev/ws");

#if LITTLEHEARTS_PUBLIC_IDENTITY
    public static WindowsBuildIdentity Current => Public;
#else
    public static WindowsBuildIdentity Current => Developer;
#endif

    public string MutexName(string profile) => $@"Local\{MutexPrefix}-{profile}";
    public string QuitEventName(string profile) => $@"Local\{QuitEventPrefix}-{profile}";
    public string ActivationEventName(string profile) => $@"Local\{ActivationEventPrefix}-{profile}";
    public string NotificationId(string profile) => profile == "default" ? NotificationIdBase : $"{NotificationIdBase}.{profile}";

    public bool IsInstalledExecutable(string? processPath, string localAppData, string? installedDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(processPath))
            return false;

        try
        {
            var installDirectory = string.IsNullOrWhiteSpace(installedDirectory)
                ? Path.Combine(localAppData, "Programs", InstallFolder)
                : installedDirectory;
            var expected = Path.GetFullPath(Path.Combine(installDirectory, ExecutableName));
            return string.Equals(Path.GetFullPath(processPath), expected, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }
}
