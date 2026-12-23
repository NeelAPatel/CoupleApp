using Microsoft.Win32;

namespace LittleHearts;

internal static class LoginRegistration
{
    public static void Apply(bool enabled)
    {
        if (Environment.GetEnvironmentVariable("LITTLEHEARTS_PROFILE") is not null) return;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled)
        {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable.");
            key.SetValue("LittleHearts", $"\"{executable}\"");
        }
        else key.DeleteValue("LittleHearts", false);
    }
}
