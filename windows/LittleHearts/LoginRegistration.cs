using LittleHearts.Core;
using Microsoft.Win32;

namespace LittleHearts;

internal static class LoginRegistration
{
    public static void Apply(bool enabled, string profile)
    {
        if (profile != "default")
            return;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled)
        {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable.");
            key.SetValue(WindowsBuildIdentity.Current.LoginEntryName, $"\"{executable}\" --login");
        }
        else
            key.DeleteValue(WindowsBuildIdentity.Current.LoginEntryName, false);
    }
}
