using LittleHearts.Core;
using Xunit;

public class BuildIdentityTests
{
    [Fact]
    public void PublicIdentityMatchesThePublishedWindowsIdentifiers()
    {
        var identity = WindowsBuildIdentity.Public;
        Assert.Equal("Little Hearts", identity.DisplayName);
        Assert.Equal("{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}", identity.InstallerAppId);
        Assert.Equal("{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}_is1", identity.UninstallEntryName);
        Assert.Equal("LittleHearts", identity.InstallFolder);
        Assert.Equal("LittleHearts.exe", identity.ExecutableName);
        Assert.Equal("LittleHearts", identity.DataRoot);
        Assert.Equal("LittleHearts", identity.MutexPrefix);
        Assert.Equal("LittleHearts-quit", identity.QuitEventPrefix);
        Assert.Equal("LittleHearts-activate", identity.ActivationEventPrefix);
        Assert.Equal("LittleHearts", identity.LoginEntryName);
        Assert.Equal("LittleHearts", identity.NotificationIdBase);
        Assert.Equal("LittleHearts.WidBarWidget", identity.WidBarPackageName);
        Assert.Equal("CN=Developer", identity.WidBarPublisher);
        Assert.Equal("Developer", identity.WidBarPublisherDisplayName);
        Assert.Equal("com.widbar.widget", identity.WidBarExtensionName);
        Assert.Equal("widget", identity.WidBarExtensionId);
        Assert.Equal("WidBarWidget1.ExtensionApp", identity.WidBarProcessName);
        Assert.Equal("com.littlehearts.widget", identity.WidBarPluginId);
        Assert.Equal("wss://littlehearts-relay.neobuilds.workers.dev/ws", identity.RelayUrl);
        Assert.Equal(@"Local\LittleHearts-default", identity.MutexName("default"));
        Assert.Equal(@"Local\LittleHearts-quit-default", identity.QuitEventName("default"));
        Assert.Equal(@"Local\LittleHearts-activate-default", identity.ActivationEventName("default"));
        Assert.Equal("LittleHearts.profile-a", identity.NotificationId("profile-a"));
    }

    [Fact]
    public void DeveloperIdentityDoesNotReuseAnyPublicIdentifier()
    {
        var publicValues = typeof(WindowsBuildIdentity).GetProperties()
            .Where(property => property.PropertyType == typeof(string))
            .Select(property => (string)property.GetValue(WindowsBuildIdentity.Public)!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var developerValues = typeof(WindowsBuildIdentity).GetProperties()
            .Where(property => property.PropertyType == typeof(string))
            .Select(property => (string)property.GetValue(WindowsBuildIdentity.Developer)!)
            .ToArray();

        Assert.All(developerValues, value => Assert.DoesNotContain(value, publicValues));
        Assert.Equal("Little Hearts Developer", WindowsBuildIdentity.Developer.DisplayName);
        Assert.Equal("LittleHeartsDeveloper.exe", WindowsBuildIdentity.Developer.ExecutableName);
        Assert.Equal("wss://littlehearts-relay-test.neobuilds.workers.dev/ws", WindowsBuildIdentity.Developer.RelayUrl);
    }

    [Fact]
    public void CurrentIdentityMatchesTheBuildSwitch()
    {
#if LITTLEHEARTS_PUBLIC_IDENTITY
        Assert.Equal(WindowsBuildIdentity.Public, WindowsBuildIdentity.Current);
#else
        Assert.Equal(WindowsBuildIdentity.Developer, WindowsBuildIdentity.Current);
#endif
    }

    [Fact]
    public void PublicIdentityOwnsOnlyItsInstalledExecutablePath()
    {
        var identity = WindowsBuildIdentity.Public;
        Assert.True(identity.IsInstalledExecutable(@"C:\Users\Example\AppData\Local\Programs\LittleHearts\LittleHearts.exe", @"C:\Users\Example\AppData\Local"));
        Assert.True(identity.IsInstalledExecutable(@"D:\Private Apps\LittleHearts\LittleHearts.exe", @"C:\Users\Example\AppData\Local", @"D:\Private Apps\LittleHearts"));
        Assert.False(identity.IsInstalledExecutable(@"C:\Users\Example\Downloads\LittleHearts.exe", @"C:\Users\Example\AppData\Local"));
        Assert.False(identity.IsInstalledExecutable(@"C:\Users\Example\AppData\Local\Programs\LittleHeartsDeveloper\LittleHeartsDeveloper.exe", @"C:\Users\Example\AppData\Local"));
        Assert.False(identity.IsInstalledExecutable(null, @"C:\Users\Example\AppData\Local"));
    }

    [Fact]
    public void InstalledBehaviorIsControlledSeparatelyFromIdentity()
    {
#if LITTLEHEARTS_INSTALLED_BUILD
        Assert.True(WindowsBuildIdentity.UsesInstalledBehavior);
#else
        Assert.False(WindowsBuildIdentity.UsesInstalledBehavior);
#endif
    }
}
