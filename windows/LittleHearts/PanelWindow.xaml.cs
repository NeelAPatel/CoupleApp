using LittleHearts.Core;
using LittleHearts.Pages;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class PanelWindow : Window
{
    private const double PanelWidth = 380;
    private const double PanelHeight = 600;
    private const double PanelMargin = 8;
    private const uint AppBarGetTaskbarPosition = 0x00000005;
    private const uint MonitorDefaultToNearest = 2;
    private const uint TaskbarLeft = 0;
    private const uint TaskbarTop = 1;
    private readonly CoupleClient client;
    private readonly AppWindow appWindow;
    private readonly DispatcherQueueTimer deactivationTimer;
    private readonly bool keepOpen;
    private readonly PanelPageContext pageContext;
    private PanelStateBucket? currentBucket;
    private AppBackground? appliedBackground;
    private DateTime lastDeactivationHide = DateTime.MinValue;

    public PanelWindow(CoupleClient client, string logPath, string profile, bool keepOpen = false)
    {
        InitializeComponent();
        this.client = client;
        this.keepOpen = keepOpen;
        pageContext = new PanelPageContext(client, PanelFrame, logPath, profile);
        PanelFrame.CacheSize = 9;
        PanelFrame.KeyDown += OnPanelKeyDown;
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
            current = VisualTreeHelper.GetParent(current);
        }

        args.Handled = true;
        PanelFrame.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
    }

    private void OnClientChanged() => DispatcherQueue.TryEnqueue(RefreshViews);

    private void RefreshViews()
    {
        appWindow.IsShownInSwitchers = client.Settings.ShowInTaskbar;
        if (appliedBackground != client.Settings.Background)
        {
            appliedBackground = client.Settings.Background;
            SystemBackdrop = appliedBackground == AppBackground.Acrylic
                ? new DesktopAcrylicBackdrop()
                : new MicaBackdrop();
        }

        PanelFrame.RequestedTheme = client.Settings.Theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };

        var bucket = StateBucket(client.State);
        var route = RouteForState(client.State, client.HasProfile);
        if (currentBucket != bucket)
        {
            var previousBucket = currentBucket;
            currentBucket = bucket;
            PanelFrame.BackStack.Clear();
            if (previousBucket is null || bucket is PanelStateBucket.Unpaired or PanelStateBucket.Unlinking)
            {
                PanelFrame.Navigate(PanelPageContext.PageType(route), pageContext);
            }
            else
            {
                PanelFrame.Navigate(PanelPageContext.PageType(route), pageContext, new Microsoft.UI.Xaml.Media.Animation.DrillInNavigationTransitionInfo());
                PanelFrame.BackStack.Clear();
            }
            return;
        }

        if (bucket == PanelStateBucket.Pairing
            && PanelFrame.Content is PanelPage currentPage
            && currentPage.Route != route)
        {
            pageContext.Navigate(route, drillIn: true);
            return;
        }

        (PanelFrame.Content as PanelPage)?.Refresh();
    }

    private static PanelStateBucket StateBucket(ClientState state) => state switch
    {
        ClientState.Unpaired => PanelStateBucket.Unpaired,
        ClientState.Creating or ClientState.Joining or ClientState.Comparing => PanelStateBucket.Pairing,
        ClientState.Paired => PanelStateBucket.Paired,
        ClientState.UnlinkPending => PanelStateBucket.Unlinking,
        _ => PanelStateBucket.Unpaired
    };

    private static PanelPageRoute RouteForState(ClientState state, bool hasProfile) => state switch
    {
        ClientState.Creating => PanelPageRoute.YourCode,
        ClientState.Joining => PanelPageRoute.EnterCode,
        ClientState.Comparing => PanelPageRoute.ConfirmPair,
        ClientState.Paired when !hasProfile => PanelPageRoute.NamePartner,
        ClientState.Paired => PanelPageRoute.Paired,
        ClientState.UnlinkPending => PanelPageRoute.Paired,
        _ => PanelPageRoute.FirstRun
    };

    private void ResizeAndPosition()
    {
        var layout = GetPrimaryTaskbarLayout();
        if (!appWindow.IsVisible)
            appWindow.Move(new PointInt32(layout.WorkArea.Left, layout.WorkArea.Top));

        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        layout = layout with { Dpi = dpi == 0 ? 96 : dpi };
        ResizeToPanelHeight(layout.WorkArea, layout.Dpi);
        PositionNextToTaskbar(layout);
    }

    public void Toggle()
    {
        deactivationTimer.Stop();
        if (appWindow.IsVisible)
        {
            ClosePanel(false);
            return;
        }

        if ((DateTime.UtcNow - lastDeactivationHide).TotalMilliseconds < 500) return;
        OpenPanel();
    }

    public void Open() => OpenPanel();

    public void ShowSettings()
    {
        if (client.State != ClientState.Paired) return;
        OpenPanel();
        pageContext.Navigate(PanelPageRoute.Settings, drillIn: true);
    }

    public async void ShowUnlinkConfirmation()
    {
        if (client.State != ClientState.Paired) return;
        ShowSettings();
        if (PanelFrame.Content is SettingsPage settingsPage)
            await settingsPage.ConfirmUnlinkAsync();
    }

    private void OpenPanel()
    {
        deactivationTimer.Stop();
        RefreshViews();
        ResizeAndPosition();
        Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(this));
    }

    private void ClosePanel(bool deactivated)
    {
        if (deactivated) lastDeactivationHide = DateTime.UtcNow;
        appWindow.Hide();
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
            ClosePanel(true);
    }

    private void ResizeToPanelHeight(NativeRect workArea, uint dpi)
    {
        var scale = dpi == 0 ? 1 : dpi / 96.0;
        var widthDip = Math.Min(PanelWidth, Math.Max(1, workArea.Width / scale));
        var heightDip = Math.Min(PanelHeight, Math.Max(1, workArea.Height / scale));
        PanelFrame.Width = widthDip;
        PanelFrame.Height = heightDip;
        var widthPixels = Math.Max(1, (int)Math.Ceiling(widthDip * scale));
        var heightPixels = Math.Max(1, (int)Math.Ceiling(heightDip * scale));
        ResizeClientExactly(new SizeInt32(widthPixels, heightPixels));
    }

    private void PositionNextToTaskbar(TaskbarLayout layout)
    {
        var width = appWindow.Size.Width;
        var height = appWindow.Size.Height;
        var work = layout.WorkArea;
        var margin = (int)Math.Ceiling(PanelMargin * layout.Dpi / 96.0);
        var x = layout.Edge == TaskbarLeft ? work.Left + margin : work.Right - width - margin;
        var y = layout.Edge == TaskbarTop ? work.Top + margin : work.Bottom - height - margin;
        x = Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width));
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height));
        appWindow.Move(new PointInt32(x, y));
    }

    private TaskbarLayout GetPrimaryTaskbarLayout()
    {
        var taskbar = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        if (SHAppBarMessage(AppBarGetTaskbarPosition, ref taskbar) != UIntPtr.Zero)
        {
            var monitor = MonitorFromRect(ref taskbar.Rect, MonitorDefaultToNearest);
            var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref monitorInfo))
                return new(monitorInfo.Work, 96, taskbar.Edge);
        }

        var fallback = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        return new(new NativeRect
        {
            Left = fallback.X,
            Top = fallback.Y,
            Right = fallback.X + fallback.Width,
            Bottom = fallback.Y + fallback.Height
        }, 96, 3);
    }

    // AppWindow.ResizeClient adds a title bar's height when the window has a border but no title bar,
    // so size the outer window from the real Win32 client area instead.
    private void ResizeClientExactly(SizeInt32 size)
    {
        GetClientRect(WindowNative.GetWindowHandle(this), out var clientRect);
        var outer = appWindow.Size;
        appWindow.Resize(new SizeInt32(size.Width + outer.Width - clientRect.Width, size.Height + outer.Height - clientRect.Height));
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr window, out NativeRect rect);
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

    private sealed record TaskbarLayout(NativeRect WorkArea, uint Dpi, uint Edge);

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
