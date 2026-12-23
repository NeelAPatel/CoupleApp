using LittleHearts.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class PanelWindow : Window
{
    private const double PanelWidth = 380;
    private const double PanelMargin = 8;
    private const uint AppBarGetTaskbarPosition = 0x00000005;
    private const uint MonitorDefaultToNearest = 2;
    private const uint TaskbarLeft = 0;
    private const uint TaskbarTop = 1;
    private const uint TaskbarRight = 2;
    private readonly CoupleClient client;
    private readonly AppWindow appWindow;
    private readonly DispatcherQueueTimer deactivationTimer;
    private readonly bool keepOpen;
    private bool showingSettings;
    private readonly Views.ProfileView profileView;
    private bool showingProfile;

    public PanelWindow(CoupleClient client, string logPath, string profile, bool keepOpen = false)
    {
        InitializeComponent();
        PanelScroller.KeyDown += OnPanelKeyDown;
        SystemBackdrop = new Microsoft.UI.Xaml.Media.DesktopAcrylicBackdrop();
        this.client = client;
        profileView = new Views.ProfileView(client) { Visibility = Visibility.Collapsed };
        ContentRoot.Children.Add(profileView);
        profileView.Finished += () => { showingProfile = false; if (showingSettings) SettingsViewControl.Update(); RefreshViews(); };
        profileView.SizeChanged += OnVisibleContentSizeChanged;
        SettingsViewControl.EditProfileRequested += picker => ShowProfile(true, picker);
        PairedViewControl.EditProfileRequested += () => ShowProfile(true, false);
        this.keepOpen = keepOpen;
        Title = "Little Hearts";
        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(true, false);
            presenter.IsResizable = false;
            presenter.IsAlwaysOnTop = true;
        }

        var windowHandle = WindowNative.GetWindowHandle(this);
        var cornerPreference = 2; // DWMWCP_ROUND; unsupported systems ignore the request.
        var borderColor = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        _ = DwmSetWindowAttribute(windowHandle, 33, ref cornerPreference, sizeof(int));
        _ = DwmSetWindowAttribute(windowHandle, 34, ref borderColor, sizeof(int));

        UnpairedViewControl.Initialize(client, logPath);
        PairingViewControl.Initialize(client);
        PairedViewControl.Initialize(client, logPath);
        SettingsViewControl.Initialize(client, logPath, profile);
        SettingsViewControl.BackRequested += () => { showingSettings = false; RefreshViews(); };
        PairedViewControl.SettingsRequested += ShowSettings;
        SettingsViewControl.SizeChanged += OnVisibleContentSizeChanged;
        UnpairedViewControl.SizeChanged += OnVisibleContentSizeChanged;
        PairingViewControl.SizeChanged += OnVisibleContentSizeChanged;
        PairedViewControl.SizeChanged += OnVisibleContentSizeChanged;

        deactivationTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        deactivationTimer.Interval = TimeSpan.FromMilliseconds(140);
        deactivationTimer.IsRepeating = false;
        deactivationTimer.Tick += OnDeactivationTimerTick;

        Activated += OnActivated;
        client.Changed += OnClientChanged;
        RefreshViews();
    }

    private void OnPanelKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs args)
    {
        if (args.Key != Windows.System.VirtualKey.Escape) return;

        DependencyObject? current = args.OriginalSource as DependencyObject;
        while (current is not null)
        {
            if (current is ContentDialog) return;
            if (current is ComboBox { IsDropDownOpen: true }) return;
            current = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(current);
        }

        args.Handled = true;
        PanelScroller.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
    }

    private void OnClientChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            RefreshViews();

            if (appWindow.IsVisible)
            {
                ResizeAndPosition();
            }
        });
    }

    private void OnVisibleContentSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (appWindow.IsVisible && sender is FrameworkElement { Visibility: Visibility.Visible })
        {
            ResizeAndPosition();
        }
    }

    private void ResizeAndPosition()
    {
        var layout = GetPrimaryTaskbarLayout();
        if (!appWindow.IsVisible)
        {
            appWindow.Move(new PointInt32(layout.WorkArea.Left, layout.WorkArea.Top));
        }

        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        layout = layout with { Dpi = dpi == 0 ? 96 : dpi };
        ResizeToContent(layout.WorkArea, layout.Dpi);
        PositionNextToTaskbar(layout);
    }

    private void RefreshViews()
    {
        if (client.State == ClientState.Paired && !client.HasProfile && !showingProfile)
        {
            showingProfile = true;
            profileView.Start(false);
        }
        PanelScroller.RequestedTheme = client.Settings.Theme switch { AppTheme.Light => ElementTheme.Light, AppTheme.Dark => ElementTheme.Dark, _ => ElementTheme.Default };
        UnpairedViewControl.Update();
        PairingViewControl.Update();
        PairedViewControl.Update();

        UnpairedViewControl.Visibility = Visibility.Collapsed;
        PairingViewControl.Visibility = Visibility.Collapsed;
        PairedViewControl.Visibility = Visibility.Collapsed;
        SettingsViewControl.Visibility = Visibility.Collapsed;
        profileView.Visibility = showingProfile && client.State == ClientState.Paired ? Visibility.Visible : Visibility.Collapsed;
        if (profileView.Visibility == Visibility.Visible) return;
        if (showingSettings && client.State == ClientState.Paired)
        {
            SettingsViewControl.Visibility = Visibility.Visible;
            return;
        }
        showingSettings = false;

        switch (client.State)
        {
            case ClientState.Unpaired:
                UnpairedViewControl.Visibility = Visibility.Visible;
                break;
            case ClientState.Creating:
            case ClientState.Joining:
            case ClientState.Comparing:
                PairingViewControl.Visibility = Visibility.Visible;
                break;
            case ClientState.Paired:
            case ClientState.UnlinkPending:
                PairedViewControl.Visibility = Visibility.Visible;
                break;
        }
    }

    public void Toggle()
    {
        deactivationTimer.Stop();

        if (appWindow.IsVisible)
        {
            appWindow.Hide();
            return;
        }

        OpenPanel();
    }

    public void Open()
    {
        OpenPanel();
    }

    private void ShowProfile(bool edit, bool picker) { showingProfile = true; profileView.Start(edit, picker); RefreshViews(); }

    public void ShowSettings()
    {
        if (client.State != ClientState.Paired) return;
        showingSettings = true;
        SettingsViewControl.Update();
        OpenPanel();
    }

    public async void ShowUnlinkConfirmation()
    {
        if (client.State != ClientState.Paired) return;
        ShowSettings();
        await SettingsViewControl.ConfirmUnlinkAsync();
    }

    private void OpenPanel()
    {
        deactivationTimer.Stop();
        RefreshViews();

        if (appWindow.IsVisible)
        {
            ResizeAndPosition();
            Activate();
            return;
        }

        ResizeAndPosition();
        Activate();
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            deactivationTimer.Stop();
            deactivationTimer.Start();
        }
        else
        {
            deactivationTimer.Stop();
        }
    }

    private void OnDeactivationTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (!keepOpen && appWindow.IsVisible)
        {
            appWindow.Hide();
        }
    }

    private void ResizeToContent(NativeRect workArea, uint dpi)
    {
        var scale = dpi == 0 ? 1 : dpi / 96.0;
        var widthDip = Math.Min(PanelWidth, Math.Max(1, workArea.Width / scale));
        var maxHeightDip = Math.Max(1, workArea.Height / scale);

        PanelScroller.Width = widthDip;
        PanelScroller.MaxHeight = maxHeightDip;
        ContentRoot.Width = widthDip;
        ContentRoot.InvalidateMeasure();
        ContentRoot.Measure(new Windows.Foundation.Size(widthDip, double.PositiveInfinity));

        var heightDip = Math.Min(Math.Ceiling(ContentRoot.DesiredSize.Height), maxHeightDip);
        var widthPixels = Math.Max(1, (int)Math.Ceiling(widthDip * scale));
        var heightPixels = Math.Max(1, (int)Math.Ceiling(heightDip * scale));

        appWindow.ResizeClient(new SizeInt32(widthPixels, heightPixels));
    }

    private void PositionNextToTaskbar(TaskbarLayout layout)
    {
        var width = appWindow.Size.Width;
        var height = appWindow.Size.Height;
        var work = layout.WorkArea;
        var margin = (int)Math.Ceiling(PanelMargin * layout.Dpi / 96.0);
        var x = layout.Edge == TaskbarLeft
            ? work.Left + margin
            : work.Right - width - margin;
        var y = layout.Edge == TaskbarTop
            ? work.Top + margin
            : work.Bottom - height - margin;

        x = Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width));
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height));

        appWindow.Move(new PointInt32(x, y));
    }

    private TaskbarLayout GetPrimaryTaskbarLayout()
    {
        var taskbar = new AppBarData
        {
            Size = Marshal.SizeOf<AppBarData>()
        };

        if (SHAppBarMessage(AppBarGetTaskbarPosition, ref taskbar) != UIntPtr.Zero)
        {
            var monitor = MonitorFromRect(ref taskbar.Rect, MonitorDefaultToNearest);
            var monitorInfo = new MonitorInfo
            {
                Size = Marshal.SizeOf<MonitorInfo>()
            };

            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref monitorInfo))
            {
                return new(monitorInfo.Work, 96, taskbar.Edge);
            }
        }

        var fallback = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var fallbackWorkArea = new NativeRect
        {
            Left = fallback.X,
            Top = fallback.Y,
            Right = fallback.X + fallback.Width,
            Bottom = fallback.Y + fallback.Height
        };
        return new(fallbackWorkArea, 96, 3);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("shell32.dll")]
    private static extern UIntPtr SHAppBarMessage(uint message, ref AppBarData data);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo monitorInfo);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public IntPtr Window;
        public uint CallbackMessage;
        public uint Edge;
        public NativeRect Rect;
        public IntPtr Parameter;
    }

    private sealed record TaskbarLayout(NativeRect WorkArea, uint Dpi, uint Edge);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }
}


