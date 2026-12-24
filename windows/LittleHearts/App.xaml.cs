using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Dispatching;
using System.Runtime.InteropServices;
using System.Text;

namespace LittleHearts;

public partial class App : Application
{
    private Mutex? mutex;
    private CoupleClient? client;
    private TrayController? tray;
    private NotificationService? notifications;
    private PanelWindow? panel;
    private SettingsWindow? settingsWindow;
    private string? logPath;
    private DispatcherQueue? dispatcherQueue;
    private string profile = "default";
    private bool shuttingDown;
#if DEBUG
    private DispatcherQueueTimer? quitFileTimer;
#endif

    public App()
    {
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var configuredProfile = Environment.GetEnvironmentVariable("LITTLEHEARTS_PROFILE");
        profile = SanitizeProfile(configuredProfile);
        RotatingFileClientLogger? logSink = null;
        try
        {
            if (configuredProfile is null)
            {
                var slot = 1;
                while (true)
                {
                    profile = slot == 1 ? "default" : $"default-{slot}";
                    mutex = new Mutex(true, $"Local\\LittleHearts-{profile}", out var created);
                    if (created) break;
                    mutex.Dispose();
                    mutex = null;
                    slot++;
                }
            }
            else
            {
                mutex = new Mutex(true, $"Local\\LittleHearts-{profile}", out var created);
                if (!created)
                {
                    ShowStartupError("Another Little Hearts instance is already running.");
                    mutex.Dispose();
                    mutex = null;
                    Exit();
                    return;
                }
            }

            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LittleHearts",
                profile);
            DebugTrace.Initialize(directory);
            var path = Path.Combine(directory, "state.dat");
            logPath = Path.Combine(directory, "app.log");
            logSink = new RotatingFileClientLogger(logPath);
            var relayUrl = Environment.GetEnvironmentVariable("LITTLEHEARTS_RELAY") ?? "wss://littlehearts-relay.neobuilds.workers.dev/ws";

            client = new CoupleClient(new Uri(relayUrl), DpapiStorage.Create(path), logSink);
            dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            client.Changed += OnClientChanged;
            var keepOpen = Environment.GetEnvironmentVariable("LITTLEHEARTS_OPEN") == "1";
            panel = new PanelWindow(client, logPath, profile, keepOpen);
            notifications = new NotificationService(client, panel, profile, directory, logPath);
            tray = new TrayController(panel, client, profile, Quit);
#if DEBUG
            var quitFile = Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_QUIT_FILE");
            if (!string.IsNullOrWhiteSpace(quitFile))
            {
                quitFileTimer = dispatcherQueue.CreateTimer();
                quitFileTimer.Interval = TimeSpan.FromMilliseconds(100);
                quitFileTimer.Tick += (_, _) =>
                {
                    if (!File.Exists(quitFile)) return;
                    quitFileTimer.Stop();
                    Quit();
                };
                quitFileTimer.Start();
            }
#endif
            await client.StartAsync();
            try { LoginRegistration.Apply(client.Settings.StartAtLogin, profile); }
            catch (Exception) { }
            if (keepOpen)
            {
                panel.Open();
            }
        }
        catch (Exception exception)
        {
            try
            {
                logSink?.Write(new(DateTimeOffset.UtcNow, ClientLogEvent.Exception, exception.GetType().Name));
            }
            catch (Exception)
            {
            }

            ShowStartupError("Little Hearts couldn't start. Please check its settings and try again.");
            await ShutdownAsync();
        }
    }

    private static string SanitizeProfile(string? profile)
    {
        if (string.IsNullOrWhiteSpace(profile))
        {
            return "default";
        }

        var builder = new StringBuilder();

        foreach (var character in profile.Trim())
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_')
            {
                builder.Append(character);
            }
            else
            {
                builder.Append('_');
            }

            if (builder.Length == 80)
            {
                break;
            }
        }

        var safeProfile = builder.ToString().Trim('.', ' ');

        if (IsReservedDeviceName(safeProfile))
        {
            safeProfile = $"_{safeProfile}";
        }

        return string.IsNullOrWhiteSpace(safeProfile) ? "default" : safeProfile;
    }

    private static bool IsReservedDeviceName(string profile)
    {
        var upper = profile.ToUpperInvariant();

        if (upper is "CON" or "PRN" or "AUX" or "NUL")
        {
            return true;
        }

        return upper.Length == 4
            && upper[3] is >= '1' and <= '9'
            && (upper.StartsWith("COM", StringComparison.Ordinal)
                || upper.StartsWith("LPT", StringComparison.Ordinal));
    }

    private static void ShowStartupError(string message)
    {
        MessageBoxW(IntPtr.Zero, message, "Little Hearts", 0x10);
    }

    private async void Quit()
    {
        await ShutdownAsync();
    }

    public async void ShowSettingsWindow(bool confirmUnlink = false)
    {
        if (client is null || client.State != ClientState.Paired || logPath is null) return;

        panel?.CloseForSettings();
        if (settingsWindow is null)
        {
            var window = new SettingsWindow(client, logPath, profile, notifications!);
            settingsWindow = window;
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(settingsWindow, window)) settingsWindow = null;
            };
        }

        settingsWindow.Activate();
        if (confirmUnlink)
        {
            try { await settingsWindow.ConfirmUnlinkAsync(); }
            catch (InvalidOperationException) when (client.State != ClientState.Paired) { }
        }
    }

    private void OnClientChanged()
    {
        if (client?.State == ClientState.Paired) return;
        dispatcherQueue?.TryEnqueue(() =>
        {
            if (client?.State == ClientState.Paired) return;
            try { settingsWindow?.Close(); }
            catch (InvalidOperationException) { }
        });
    }

    private async Task ShutdownAsync()
    {
        if (shuttingDown) return;
        shuttingDown = true;
#if DEBUG
        quitFileTimer?.Stop();
#endif
        try
        {
            if (client is not null) client.Changed -= OnClientChanged;
            notifications?.Dispose();
            tray?.Dispose();
            if (client is not null)
            {
                await client.QuitAsync();
                await client.DisposeAsync();
            }
            settingsWindow?.Close();
            panel?.Close();
        }
        catch (Exception)
        {
        }
        finally
        {
            mutex?.Dispose();
            Exit();
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr window, string text, string caption, uint type);
}
