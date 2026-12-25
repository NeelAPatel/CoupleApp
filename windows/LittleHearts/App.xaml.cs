using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Dispatching;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Windows.UI.Notifications;

namespace LittleHearts;

public partial class App : Application
{
    private Mutex? mutex;
    private EventWaitHandle? quitEvent;
    private DispatcherQueueTimer? quitTimer;
#if LITTLEHEARTS_RELEASE
    private EventWaitHandle? activationEvent;
    private DispatcherQueueTimer? activationTimer;
#endif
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
        if (Environment.GetCommandLineArgs().Contains("--uninstall"))
        {
            var commandLine = Environment.GetCommandLineArgs();
            var reportIndex = Array.IndexOf(commandLine, "--failure-report");
            Environment.Exit(await UninstallAsync(commandLine.Contains("--keep-pairing"), reportIndex >= 0 && reportIndex + 1 < commandLine.Length ? commandLine[reportIndex + 1] : null));
            return;
        }
        var configuredProfile = Environment.GetEnvironmentVariable("LITTLEHEARTS_PROFILE");
        profile = SanitizeProfile(configuredProfile);
        RotatingFileClientLogger? logSink = null;
        try
        {
#if LITTLEHEARTS_RELEASE
            activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, $"Local\\LittleHearts-activate-{profile}");
            mutex = new Mutex(true, $"Local\\LittleHearts-{profile}", out var created);
            if (!created)
            {
                activationEvent.Set();
                activationEvent.Dispose();
                mutex.Dispose();
                Exit();
                return;
            }
#else
            if (configuredProfile is null)
            {
                var slot = 1;
                while (true)
                {
                    profile = slot == 1 ? "default" : $"default-{slot}";
                    mutex = new Mutex(true, $"Local\\LittleHearts-{profile}", out var created);
                    if (created)
                        break;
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

#endif
            quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, $"Local\\LittleHearts-quit-{profile}");
            dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            quitTimer = dispatcherQueue.CreateTimer();
            quitTimer.Interval = TimeSpan.FromMilliseconds(200);
            quitTimer.Tick += (_, _) => { if (quitEvent?.WaitOne(0) == true) Quit(); };
            quitTimer.Start();
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LittleHearts",
                profile);
            DebugTrace.Initialize(directory);
            var path = Path.Combine(directory, "state.dat");
            logPath = Path.Combine(directory, "app.log");
            logSink = new RotatingFileClientLogger(logPath);
            client = new CoupleClient(RelayUrl(), DpapiStorage.Create(path), logSink);
            dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            client.Changed += OnClientChanged;
            var keepOpen = Environment.GetEnvironmentVariable("LITTLEHEARTS_OPEN") == "1";
            panel = new PanelWindow(client, logPath, profile, keepOpen);
            notifications = new NotificationService(client, panel, profile, directory, logPath);
            tray = new TrayController(panel, client, profile, Quit);
#if LITTLEHEARTS_RELEASE
            activationTimer = dispatcherQueue.CreateTimer();
            activationTimer.Interval = TimeSpan.FromMilliseconds(200);
            activationTimer.Tick += (_, _) => { if (activationEvent?.WaitOne(0) == true) panel.Open(); };
            activationTimer.Start();
#endif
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
            try
            {
                LoginRegistration.Apply(client.Settings.StartAtLogin, profile);
            }
            catch (Exception) { }
#if LITTLEHEARTS_RELEASE
            // Opened by hand: show the panel, so the launch is visible. At login, stay in the tray.
            if (!Environment.GetCommandLineArgs().Contains("--login")) keepOpen = true;
#endif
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

    private static Uri RelayUrl()
    {
#if LITTLEHEARTS_RELEASE
        const string defaultRelay = "wss://littlehearts-relay.neobuilds.workers.dev/ws";
#else
        const string defaultRelay = "wss://littlehearts-relay-test.neobuilds.workers.dev/ws";
#endif
        var builtRelay = System.Reflection.CustomAttributeExtensions
            .GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>(typeof(App).Assembly)
            .FirstOrDefault(attribute => attribute.Key == "DefaultRelay")?.Value;
        return new Uri(Environment.GetEnvironmentVariable("LITTLEHEARTS_RELAY") ?? builtRelay ?? defaultRelay);
    }

    private static async Task<int> UninstallAsync(bool keepPairing, string? failureReport)
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(@"Local\LittleHearts-quit-default");
            signal.Set();
        }
        catch (Exception) { }
        try
        {
            await UninstallProcesses.StopOthersAsync(Environment.ProcessPath!, TimeSpan.FromSeconds(5));
        }
        catch (Exception) { }
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LittleHearts");
        var unlinked = true;
        try
        {
            var path = Path.Combine(root, "default", "state.dat");
            if (!keepPairing && UninstallCleanup.HasSavedData(path))
            {
                await using var uninstallClient = new CoupleClient(RelayUrl(), DpapiStorage.Create(path));
                unlinked = await UninstallUnlink.RunAsync(uninstallClient, TimeSpan.FromSeconds(5));
            }
        }
        catch (Exception) { unlinked = false; }
        IReadOnlyList<string> toastIds = Array.Empty<string>();
        try
        {
            toastIds = UninstallCleanup.FindAppIds(Registry.CurrentUser);
        }
        catch (Exception) { }
        try
        {
            if (keepPairing)
                await UninstallCleanup.KeepAsync(root, Registry.CurrentUser, DpapiStorage.Create(Path.Combine(root, "default", "state.dat")));
            else
                await UninstallCleanup.RemoveAsync(root, Registry.CurrentUser);
        }
        catch (Exception e)
        {
            if (failureReport is not null && e is KeepFilesException files)
                try
                {
                    await File.WriteAllLinesAsync(failureReport, files.Paths);
                }
                catch (Exception) { }
            return 2;
        }
        foreach (var id in toastIds)
            try
            {
                ToastNotificationManager.History.Clear(id);
            }
            catch (Exception) { }
        return unlinked ? 0 : 1;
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
        if (client is null || client.State != ClientState.Paired || logPath is null)
            return;

        panel?.CloseForSettings();
        if (settingsWindow is null)
        {
            var window = new SettingsWindow(client, logPath, profile, notifications!);
            settingsWindow = window;
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(settingsWindow, window))
                    settingsWindow = null;
            };
        }

        settingsWindow.Activate();
        if (confirmUnlink)
        {
            try
            {
                await settingsWindow.ConfirmUnlinkAsync();
            }
            catch (InvalidOperationException) when (client.State != ClientState.Paired) { }
        }
    }

    private void OnClientChanged()
    {
        if (client?.State == ClientState.Paired)
            return;
        dispatcherQueue?.TryEnqueue(() =>
        {
            if (client?.State == ClientState.Paired)
                return;
            try
            {
                settingsWindow?.Close();
            }
            catch (InvalidOperationException) { }
        });
    }

    private async Task ShutdownAsync()
    {
        if (shuttingDown)
            return;
        shuttingDown = true;
#if DEBUG
        quitFileTimer?.Stop();
#endif
        try
        {
            if (client is not null)
                client.Changed -= OnClientChanged;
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
            quitTimer?.Stop();
            quitEvent?.Dispose();
#if LITTLEHEARTS_RELEASE
            activationTimer?.Stop();
            activationEvent?.Dispose();
#endif
            mutex?.Dispose();
            Exit();
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr window, string text, string caption, uint type);
}
