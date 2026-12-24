using Microsoft.Win32;

namespace LittleHearts;

internal static class LoginRegistration
{
    public static void Apply(bool enabled, string profile)
    {
#if LITTLEHEARTS_RELEASE
        if (profile != "default") return;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled)
        {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable.");
            key.SetValue("LittleHearts", $"\"{executable}\" --login");
        }
        else key.DeleteValue("LittleHearts", false);
#endif
    }
}
