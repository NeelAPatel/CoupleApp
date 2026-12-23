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
    private FrameworkElement? currentView;
    private TransitionRun? activeTransition;
    private DispatcherQueueTimer? resizeTimer;
    private int? transitionHeightPixels;
    private Microsoft.UI.Xaml.Media.Animation.Storyboard? panelMotion;
    private bool closing;
    private DateTime lastDeactivationHide = DateTime.MinValue;
    private int resizeGeneration;

    public PanelWindow(CoupleClient client, string logPath, string profile, bool keepOpen = false)
    {
        InitializeComponent();
        Motion.InteractiveControls(ContentRoot);
        PanelScroller.KeyDown += OnPanelKeyDown;

        this.client = client;
        profileView = new Views.ProfileView(client) { Visibility = Visibility.Collapsed };
        ContentRoot.Children.Add(profileView);
        profileView.Finished += () => { showingProfile = false; if (showingSettings) SettingsViewControl.Update(); RefreshViews(); };
        profileView.TransitionRequested += (from, to, forward) => TransitionView(from, to, forward, false);
        profileView.SizeChanged += OnVisibleContentSizeChanged;
        UnpairedViewControl.TransitionRequested += (from, to, forward) => TransitionView(from, to, forward, false);
        PairingViewControl.TransitionRequested += (from, to, forward) => TransitionView(from, to, forward, false);
        SettingsViewControl.EditProfileRequested += picker => ShowProfile(true, picker);
        PairedViewControl.EditProfileRequested += () => ShowProfile(true, false);
        PairedViewControl.EditAvatarRequested += () => ShowProfile(true, true);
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
        PairedViewControl.LayoutMotionCompleted += () => DispatcherQueue.TryEnqueue(() =>
        {
            if (appWindow.IsVisible && activeTransition is null) ResizeAndPosition();
        });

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

            if (appWindow.IsVisible && activeTransition is null)
            {
                ResizeAndPosition();
            }
        });
    }

    private void OnVisibleContentSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (activeTransition is null && appWindow.IsVisible && sender is FrameworkElement { Visibility: Visibility.Visible })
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
        appWindow.IsShownInSwitchers = client.Settings.ShowInTaskbar;
        SystemBackdrop = client.Settings.Background == AppBackground.Acrylic ? new Microsoft.UI.Xaml.Media.DesktopAcrylicBackdrop() : new Microsoft.UI.Xaml.Media.MicaBackdrop();
        PanelScroller.RequestedTheme = client.Settings.Theme switch { AppTheme.Light => ElementTheme.Light, AppTheme.Dark => ElementTheme.Dark, _ => ElementTheme.Default };
        UnpairedViewControl.Update();
        PairingViewControl.Update();
        PairedViewControl.Update();

        FrameworkElement next;
        if (showingProfile && client.State == ClientState.Paired) next = profileView;
        else if (showingSettings && client.State == ClientState.Paired) next = SettingsViewControl;
        else
        {
            showingSettings = false;
            next = client.State switch
            {
                ClientState.Creating or ClientState.Joining or ClientState.Comparing => PairingViewControl,
                ClientState.Paired or ClientState.UnlinkPending => PairedViewControl,
                _ => UnpairedViewControl
            };
        }
        Navigate(next);
    }

    private int ViewDepth(FrameworkElement view) => view == UnpairedViewControl ? 0 : view == PairingViewControl ? 2 : view == PairedViewControl ? 3 : view == SettingsViewControl ? 4 : 5;

    private void Navigate(FrameworkElement next)
    {
        if (currentView == next)
        {
            if (activeTransition is null) ScheduleResize();
            return;
        }
        var old = currentView;
        var direction = old is null || ViewDepth(next) >= ViewDepth(old) ? 1 : -1;
        TransitionView(old, next, direction > 0, true);
        // Otherwise focus jumps to the first control of the new view and draws a ring round it.
        if (old is not null) PanelScroller.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
    }

    private void TransitionView(FrameworkElement? from, FrameworkElement to, bool forward, bool rootChange)
    {
        CancelActiveTransition();
        if (rootChange)
        {
            currentView = to;
            foreach (var child in ContentRoot.Children.OfType<FrameworkElement>())
            {
                child.Visibility = child == from || child == to ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        if (from == to)
        {
            to.Visibility = Visibility.Visible;
            ScheduleResize();
            return;
        }

        var root = TopLevelView(to);
        to.Visibility = Visibility.Visible;
        var fromVisibility = from?.Visibility;
        if (from is not null) from.Visibility = Visibility.Collapsed;
        transitionHeightPixels = MeasureHeightPixels(root);
        if (from is not null) from.Visibility = fromVisibility ?? Visibility.Visible;

        // A root change swaps two top-level views; a nested one must stay inside the current view.
        var canAnimate = from is not null && appWindow.IsVisible && Motion.Enabled && (rootChange || (TopLevelView(from) == currentView && root == currentView));
        if (from is null || !canAnimate)
        {
            if (from is not null) from.Visibility = Visibility.Collapsed;
            to.Visibility = Visibility.Visible;
            ResetMotion(from);
            ResetMotion(to);
            transitionHeightPixels = null;
            ScheduleResize();
            return;
        }

        from.Visibility = Visibility.Visible;
        to.Visibility = Visibility.Visible;
        var run = new TransitionRun(from, to);
        activeTransition = run;
        // Full width, same easing on both, so the two views stay side by side and never overlap.
        double travel = forward ? PanelWidth : -PanelWidth;
        Motion.Animate(from, 0, -travel, 1, 0.4, true, null, false, 320);
        Motion.Animate(to, travel, 0, 0.4, 1, true, () => CompleteTransition(run), false, 320);
        ResizeAndPosition();
    }

    private void CompleteTransition(TransitionRun run)
    {
        if (!ReferenceEquals(activeTransition, run)) return;
        run.From.Visibility = Visibility.Collapsed;
        run.To.Visibility = Visibility.Visible;
        ResetMotion(run.From);
        ResetMotion(run.To);
        activeTransition = null;
        if (resizeTimer is null)
        {
            transitionHeightPixels = null;
            ScheduleResize();
        }
    }

    private void CancelActiveTransition()
    {
        if (activeTransition is not { } run) return;
        Motion.Stop(run.From);
        Motion.Stop(run.To);
        run.From.Visibility = Visibility.Collapsed;
        run.To.Visibility = Visibility.Visible;
        ResetMotion(run.From);
        ResetMotion(run.To);
        activeTransition = null;
        transitionHeightPixels = null;
        resizeTimer?.Stop();
        resizeTimer = null;
        resizeGeneration++;
    }

    private static void ResetMotion(FrameworkElement? element)
    {
        if (element is null) return;
        Motion.Stop(element);
        element.Opacity = 1;
        element.RenderTransform = null;
    }

    private FrameworkElement TopLevelView(FrameworkElement element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (ReferenceEquals(current, ContentRoot)) break;
            if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(current) == ContentRoot && current is FrameworkElement root) return root;
            current = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(current);
        }
        return element;
    }

    private int MeasureHeightPixels(FrameworkElement root)
    {
        var layout = GetPrimaryTaskbarLayout();
        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        var scale = (dpi == 0 ? 96 : dpi) / 96.0;
        var widthDip = Math.Min(PanelWidth, Math.Max(1, layout.WorkArea.Width / scale));
        var maxHeightDip = Math.Max(1, layout.WorkArea.Height / scale);
        PanelScroller.Width = widthDip;
        PanelScroller.MaxHeight = maxHeightDip;
        ContentRoot.Width = widthDip;
        root.InvalidateMeasure();
        root.Measure(new Windows.Foundation.Size(Math.Max(1, widthDip - 40), double.PositiveInfinity));
        var heightDip = Math.Min(Math.Ceiling(root.DesiredSize.Height + 40), maxHeightDip);
        return Math.Max(1, (int)Math.Ceiling(heightDip * scale));
    }

    private void ScheduleResize() => DispatcherQueue.TryEnqueue(() => { if (appWindow.IsVisible) ResizeAndPosition(); });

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
        if (closing) { panelMotion?.Stop(); closing = false; PanelScroller.Opacity = 1; PanelScroller.RenderTransform = null; }
        RefreshViews();

        if (appWindow.IsVisible)
        {
            ResizeAndPosition();
            Activate();
            SetForegroundWindow(WindowNative.GetWindowHandle(this));
            return;
        }

        ResizeAndPosition();
        Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(this));
        panelMotion = Motion.Animate(PanelScroller, 16, 0, 0, 1, true, () => { PanelScroller.Opacity = 1; PanelScroller.RenderTransform = null; }, true);
    }

    private void ClosePanel(bool deactivated)
    {
        if (deactivated) lastDeactivationHide = DateTime.UtcNow;
        if (closing) return;
        closing = true;
        panelMotion?.Stop();
        panelMotion = Motion.Animate(PanelScroller, 0, 16, PanelScroller.Opacity, 0, false, () =>
        {
            appWindow.Hide();
            closing = false;
            PanelScroller.Opacity = 1;
            PanelScroller.RenderTransform = null;
        }, true);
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
            ClosePanel(true);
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
        var visible = currentView;
        visible?.InvalidateMeasure();
        visible?.Measure(new Windows.Foundation.Size(Math.Max(1, widthDip - 40), double.PositiveInfinity));
        var heightDip = Math.Min(Math.Ceiling((visible?.DesiredSize.Height ?? 0) + 40), maxHeightDip);
        var widthPixels = Math.Max(1, (int)Math.Ceiling(widthDip * scale));
        var heightPixels = Math.Max(1, (int)Math.Ceiling(heightDip * scale));

        var targetHeightPixels = transitionHeightPixels ?? heightPixels;
        resizeTimer?.Stop();
        resizeTimer = null;
        var generation = ++resizeGeneration;
        var start = ClientHeight();
        if (!appWindow.IsVisible || !Motion.Enabled || start == targetHeightPixels)
        {
            ResizeClientExactly(new SizeInt32(widthPixels, targetHeightPixels));
            return;
        }
        resizeTimer = Motion.AnimateValue(start, targetHeightPixels, height =>
        {
            if (generation != resizeGeneration) return;
            ResizeClientExactly(new SizeInt32(widthPixels, (int)Math.Round(height)));
            PositionNextToTaskbar(layoutForResize());
        }, () =>
        {
            if (generation != resizeGeneration) return;
            resizeTimer = null;
            if (activeTransition is null) transitionHeightPixels = null;
        });
    }

    private TaskbarLayout layoutForResize()
    {
        var layout = GetPrimaryTaskbarLayout();
        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        return layout with { Dpi = dpi == 0 ? 96 : dpi };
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

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    // AppWindow.ResizeClient adds a title bar's height when the window has a border but no title bar,
    // so size the outer window from the real Win32 client area instead.
    private void ResizeClientExactly(SizeInt32 size)
    {
        GetClientRect(WindowNative.GetWindowHandle(this), out var client);
        var outer = appWindow.Size;
        appWindow.Resize(new SizeInt32(size.Width + outer.Width - client.Width, size.Height + outer.Height - client.Height));
    }

    private int ClientHeight()
    {
        GetClientRect(WindowNative.GetWindowHandle(this), out var client);
        return client.Height;
    }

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

    private sealed record TransitionRun(FrameworkElement From, FrameworkElement To);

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


