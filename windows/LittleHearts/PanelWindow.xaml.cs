using LittleHearts.Core;
using LittleHearts.Pages;
using LittleHearts.Views;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class PanelWindow : Window
{
    private const double PanelWidth = 380;
    private const double MinimumHeight = 160;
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
    private readonly string sizePath;
    private SizeInt32? userSize;
    private readonly SubclassProc subclassProc;
    private bool sizingByUser;
    private Grid? measuredContent;
    private bool resizeQueued;
    private int navigationGeneration;
    private bool navigationPending;
    private readonly Dictionary<(Type Page, int Width, uint Dpi), int> routeHeights = new();
    private DateTime lastDeactivationHide = DateTime.MinValue;
    private Storyboard? dismissStoryboard;
    private Storyboard? entranceStoryboard;
    private bool dismissing;
    private static bool AnimationsEnabled => new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;

    public PanelWindow(CoupleClient client, string logPath, string profile, bool keepOpen = false)
    {
        InitializeComponent();
        this.client = client;
        this.keepOpen = keepOpen;
        sizePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), WindowsBuildIdentity.Current.DataRoot, profile, "window-size.json");
        try
        {
            if (System.IO.File.Exists(sizePath))
            {
                var saved = System.Text.Json.JsonSerializer.Deserialize<int[]>(System.IO.File.ReadAllText(sizePath));
                if (saved is { Length: 2 } && saved[0] > 0 && saved[1] > 0)
                    userSize = new SizeInt32(saved[0], saved[1]);
            }
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { }
        pageContext = new PanelPageContext(client, PanelFrame, logPath, profile, ShowSettings);
        PanelFrame.CacheSize = 9;
        PanelFrame.KeyDown += OnPanelKeyDown;
        if (DebugTrace.Enabled)
        {
            WindowRoot.AddHandler(UIElement.KeyDownEvent, new Microsoft.UI.Xaml.Input.KeyEventHandler((_, e) => { if (e.Key == Windows.System.VirtualKey.Escape) DebugTrace.Write($"root.escape handled={e.Handled}"); }), true);
            Microsoft.UI.Xaml.Input.FocusManager.GotFocus += (_, e) => DebugTrace.Write($"focusManager.got type={e.NewFocusedElement?.GetType().Name}");
            Microsoft.UI.Xaml.Input.FocusManager.LostFocus += (_, e) => DebugTrace.Write($"focusManager.lost type={e.OldFocusedElement?.GetType().Name}");
        }
        Title = WindowsBuildIdentity.Current.DisplayName;
        UpdateNotice.Message = $"Update {WindowsBuildIdentity.Current.DisplayName} to connect.";
        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));
        appWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "windows.ico"));

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(true, false);
            presenter.IsResizable = true;
            presenter.IsMaximizable = false;
            presenter.IsAlwaysOnTop = true;
        }

        var windowHandle = WindowNative.GetWindowHandle(this);
        var cornerPreference = 2; // DWMWCP_ROUND; unsupported systems ignore the request.
        _ = DwmSetWindowAttribute(windowHandle, 33, ref cornerPreference, sizeof(int));
        ApplyBorderColor();
        PanelFrame.ActualThemeChanged += (_, _) => ApplyBorderColor();

        deactivationTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        deactivationTimer.Interval = TimeSpan.FromMilliseconds(50);
        deactivationTimer.IsRepeating = false;
        deactivationTimer.Tick += OnDeactivationTimerTick;

        subclassProc = WindowSubclass;
        _ = SetWindowSubclass(windowHandle, subclassProc, UIntPtr.Zero, UIntPtr.Zero);
        Closed += (_, _) => RemoveWindowSubclass(windowHandle, subclassProc, UIntPtr.Zero);
        appWindow.Changed += OnAppWindowChanged;
        PanelFrame.Navigating += OnNavigating;
        PanelFrame.Navigated += OnNavigated;
        Activated += OnActivated;
        client.Changed += OnClientChanged;
        RefreshViews();
    }

    // With no border colour, Windows leaves two light pixels where the top corners start to curve.
    private void ApplyBorderColor()
    {
        var color = PanelFrame.ActualTheme == ElementTheme.Light ? 0x00F3F3F3 : 0x00202020;
        _ = DwmSetWindowAttribute(WindowNative.GetWindowHandle(this), 34, ref color, sizeof(int));
    }

    private void OnPanelKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs args)
    {
        if (args.Key != Windows.System.VirtualKey.Escape)
            return;

        DependencyObject? current = args.OriginalSource as DependencyObject;
        while (current is not null)
        {
            if (current is ContentDialog)
                return;
            if (current is ComboBox { IsDropDownOpen: true })
                return;
            current = VisualTreeHelper.GetParent(current);
        }

        args.Handled = true;
        PanelFrame.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
    }

    private void OnClientChanged()
    {
        DispatcherQueue.TryEnqueue(RefreshViews);
    }

    private void RefreshViews()
    {
        OfflineNotice.IsOpen = !client.Online;
        UpdateNotice.IsOpen = client.Error == "update_needed";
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
        var route = RouteForState(client.State, client.AboutYouCompleted);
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
                PanelFrame.Navigate(PanelPageContext.PageType(route), pageContext, new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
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

    private void OnNavigating(object sender, Microsoft.UI.Xaml.Navigation.NavigatingCancelEventArgs args)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"navigation.start type={args.SourcePageType?.Name}");
        if (userSize is not null || !appWindow.IsVisible || args.SourcePageType is null)
            return;
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        if (dpi == 0)
            dpi = 96;
        var key = (args.SourcePageType, appWindow.Size.Width, dpi);
        if (!routeHeights.TryGetValue(key, out var height))
            return;
        height = Math.Min(area.Height, height);
        if (AnimationsEnabled && height <= appWindow.Size.Height)
            return;
        var bottom = appWindow.Position.Y + appWindow.Size.Height;
        var y = Math.Clamp(bottom - height, area.Y, Math.Max(area.Y, area.Y + area.Height - height));
        if (height != appWindow.Size.Height)
            ApplyBounds(appWindow.Position.X, y, appWindow.Size.Width, height);
    }

    private Task EnqueueLowPriorityTurnAsync()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => completion.TrySetResult());
        return completion.Task;
    }

    private void OnNavigated(object sender, Microsoft.UI.Xaml.Navigation.NavigationEventArgs args)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"navigation.done type={args.Content?.GetType().Name}");
        var generation = ++navigationGeneration;
        navigationPending = true;
        PanelTitleBar.Visibility = (args.Content as PanelPage)?.HasBackButton == true ? Visibility.Visible : Visibility.Collapsed;
        if (measuredContent is not null)
            measuredContent.SizeChanged -= OnContentSizeChanged;
        measuredContent = (args.Content as PanelPage)?.Content switch
        {
            ScrollViewer { Content: Grid grid } => grid,
            Grid grid => grid,
            _ => null
        };
        if (measuredContent is not null)
            measuredContent.SizeChanged += OnContentSizeChanged;
        if (args.Content is FrameworkElement page)
        {
            if (page.IsLoaded)
                StartNavigationResize(page, generation);
            else
            {
                RoutedEventHandler? loaded = null;
                loaded = (_, _) =>
                {
                    page.Loaded -= loaded;
                    StartNavigationResize(page, generation);
                };
                page.Loaded += loaded;
            }
        }
        else
            navigationPending = false;
    }

    private async void StartNavigationResize(FrameworkElement page, int generation)
    {
        // Wait one layout turn before measuring the page.
        await EnqueueLowPriorityTurnAsync();
        if (generation != navigationGeneration || !ReferenceEquals(PanelFrame.Content, page))
            return;
        if (userSize is null && appWindow.IsVisible)
            FitContent(growOnly: AnimationsEnabled);
        // Frame has no completion event; match the 250 ms transition used by the height spike.
        if (AnimationsEnabled)
            await Task.Delay(250);
        if (generation != navigationGeneration || !ReferenceEquals(PanelFrame.Content, page))
            return;
        navigationPending = false;
        if (userSize is null && appWindow.IsVisible)
            FitContent();
    }

    private void OnBackRequested(TitleBar sender, object args) => (PanelFrame.Content as PanelPage)?.RequestBack();

    private void OnContentSizeChanged(object sender, SizeChangedEventArgs args) => QueueContentResize();

    private void QueueContentResize()
    {
        if (userSize is not null || resizeQueued)
            return;
        resizeQueued = true;
        var priority = navigationPending ? DispatcherQueuePriority.Low : DispatcherQueuePriority.Normal;
        DispatcherQueue.TryEnqueue(priority, () =>
        {
            resizeQueued = false;
            if (userSize is null && appWindow.IsVisible && (!navigationPending || (PanelFrame.Content as FrameworkElement)?.IsLoaded == true))
                FitContent(growOnly: navigationPending);
        });
    }

    private IntPtr WindowSubclass(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        const uint WmEnterSizeMove = 0x0231, WmSizing = 0x0214, WmExitSizeMove = 0x0232;
        if (message == WmEnterSizeMove)
        {
            sizingByUser = false;
        }
        if (message == WmSizing)
            sizingByUser = true;
        if (message == WmExitSizeMove && sizingByUser)
        {
            sizingByUser = false;
            SaveUserSize(appWindow.Size);
        }
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"panel.changed visible={sender.IsVisible} position={sender.Position.X},{sender.Position.Y} size={sender.Size.Width},{sender.Size.Height}");
        if (args.DidSizeChange && sizingByUser)
            userSize = sender.Size;
    }

    private void SaveUserSize(SizeInt32 size)
    {
        userSize = size;
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(sizePath)!);
            System.IO.File.WriteAllText(sizePath, System.Text.Json.JsonSerializer.Serialize(new[] { size.Width, size.Height }));
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { }
    }

    private void SetMinimumSize(uint dpi)
    {
        if (appWindow.Presenter is not OverlappedPresenter presenter)
            return;
        var scale = dpi / 96.0;
        var frame = FrameSize();
        presenter.PreferredMinimumWidth = (int)Math.Ceiling(PanelWidth * scale) + frame.Width;
        presenter.PreferredMinimumHeight = (int)Math.Ceiling(MinimumHeight * scale) + frame.Height;
    }

    // Outer window size minus the client area the content gets.
    private SizeInt32 FrameSize()
    {
        GetClientRect(WindowNative.GetWindowHandle(this), out var client);
        return new SizeInt32(appWindow.Size.Width - client.Right, appWindow.Size.Height - client.Bottom);
    }

    private int ContentHeight(int width, uint dpi, NativeRect work)
    {
        var scale = dpi / 96.0;
        if (measuredContent is null)
            return Math.Min(work.Height, (int)(600 * scale));
        measuredContent.Measure(new Windows.Foundation.Size(width / scale, double.PositiveInfinity));
        Notices.Measure(new Windows.Foundation.Size(width / scale, double.PositiveInfinity));
        PanelTitleBar.Measure(new Windows.Foundation.Size(width / scale, double.PositiveInfinity));
        return Math.Clamp((int)Math.Ceiling((measuredContent.DesiredSize.Height + Notices.DesiredSize.Height + PanelTitleBar.DesiredSize.Height) * scale),
            Math.Min(work.Height, (int)Math.Ceiling(MinimumHeight * scale)), work.Height);
    }

    private void ApplyBounds(int x, int y, int width, int height)
    {
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private void FitContent(bool growOnly = false)
    {
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var work = new NativeRect { Left = area.X, Top = area.Y, Right = area.X + area.Width, Bottom = area.Y + area.Height };
        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        if (dpi == 0)
            dpi = 96;
        SetMinimumSize(dpi);
        var frame = FrameSize();
        var width = appWindow.Size.Width;
        var height = Math.Min(work.Height, ContentHeight(width - frame.Width, dpi, work) + frame.Height);
        if (PanelFrame.Content is PanelPage page)
            routeHeights[(page.GetType(), width, dpi)] = height;
        var bottom = appWindow.Position.Y + appWindow.Size.Height;
        var y = Math.Clamp(bottom - height, work.Top, Math.Max(work.Top, work.Bottom - height));
        if (height != appWindow.Size.Height && (!growOnly || height > appWindow.Size.Height))
            ApplyBounds(appWindow.Position.X, y, width, height);
    }

    private void ResizeAndPosition()
    {
        var layout = GetPrimaryTaskbarLayout();
        var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        layout = layout with
        {
            Dpi = dpi == 0 ? 96 : dpi
        };
        SetMinimumSize(layout.Dpi);
        var work = layout.WorkArea;
        var frame = FrameSize();
        var width = Math.Min(work.Width, userSize?.Width ?? (int)Math.Ceiling(PanelWidth * layout.Dpi / 96.0) + frame.Width);
        var height = Math.Min(work.Height, userSize?.Height ?? ContentHeight(width - frame.Width, layout.Dpi, work) + frame.Height);
        var margin = (int)Math.Ceiling(PanelMargin * layout.Dpi / 96.0);
        // A resizable window has an invisible resize border on its sides and bottom.
        var x = layout.Edge == TaskbarLeft ? work.Left + margin - frame.Width / 2 : work.Right - width - margin + frame.Width / 2;
        var y = layout.Edge == TaskbarTop ? work.Top + margin : work.Bottom - height - margin + frame.Height;
        ApplyBounds(Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width)),
            Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height)), width, height);
    }

    public void Toggle()
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write("timer.deactivation.stop");
        deactivationTimer.Stop();
        if (dismissing)
        {
            if ((DateTime.UtcNow - lastDeactivationHide).TotalMilliseconds < 500)
                return;
            OpenPanel();
            return;
        }
        if (appWindow.IsVisible)
        {
            ClosePanel(false);
            return;
        }

        if ((DateTime.UtcNow - lastDeactivationHide).TotalMilliseconds < 500)
            return;
        OpenPanel();
    }

    public bool IsPanelOpen => appWindow.IsVisible && !dismissing;
    public event Action? PanelOpening;

    public void Open() => OpenPanel();

    public void ShowSettings() => ((App)Application.Current).ShowSettingsWindow();

    public void ShowUnlinkConfirmation()
    {
        if (client.State == ClientState.Paired)
            ((App)Application.Current).ShowSettingsWindow(confirmUnlink: true);
    }

    public void CloseForSettings()
    {
        if (appWindow.IsVisible)
            ClosePanel(false);
    }

    private void OpenPanel()
    {
        PanelOpening?.Invoke();
        if (DebugTrace.Enabled)
            DebugTrace.Write("timer.deactivation.stop");
        deactivationTimer.Stop();
        var wasVisible = appWindow.IsVisible;
        var wasDismissing = dismissing;
        dismissStoryboard?.Stop();
        dismissStoryboard = null;
        dismissing = false;
        entranceStoryboard?.Stop();
        entranceStoryboard = null;
        var animate = AnimationsEnabled && !wasVisible;
        var transform = animate ? new TranslateTransform
        {
            Y = GetPrimaryTaskbarLayout().Edge == TaskbarTop ? -16 : 16
        } : null;
        WindowRoot.Opacity = animate ? 0 : 1;
        WindowRoot.RenderTransform = transform;
        RefreshViews();
        ResizeAndPosition();
        Activate();
        if (animate)
        {
            var duration = new Duration(TimeSpan.FromMilliseconds(167));
            var fade = new DoubleAnimationUsingKeyFrames { Duration = duration };
            fade.KeyFrames.Add(new SplineDoubleKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(duration.TimeSpan),
                Value = 1,
                KeySpline = new KeySpline
                {
                    ControlPoint1 = new Windows.Foundation.Point(0, 0),
                    ControlPoint2 = new Windows.Foundation.Point(0, 1)
                }
            });
            var slide = new DoubleAnimationUsingKeyFrames { Duration = duration };
            slide.KeyFrames.Add(new SplineDoubleKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(duration.TimeSpan),
                Value = 0,
                KeySpline = new KeySpline
                {
                    ControlPoint1 = new Windows.Foundation.Point(0, 0),
                    ControlPoint2 = new Windows.Foundation.Point(0, 1)
                }
            });
            Storyboard.SetTarget(fade, WindowRoot);
            Storyboard.SetTargetProperty(fade, "Opacity");
            Storyboard.SetTarget(slide, transform);
            Storyboard.SetTargetProperty(slide, "Y");
            var storyboard = new Storyboard();
            storyboard.Children.Add(fade);
            storyboard.Children.Add(slide);
            entranceStoryboard = storyboard;
            storyboard.Completed += (_, _) =>
            {
                if (entranceStoryboard != storyboard)
                    return;
                entranceStoryboard = null;
                WindowRoot.Opacity = 1;
                WindowRoot.RenderTransform = null;
            };
            storyboard.Begin();
        }
        QueueContentResize();
        SetForegroundWindow(WindowNative.GetWindowHandle(this));
        if (!wasVisible || wasDismissing)
            (PanelFrame.Content as PanelPage)?.PanelOpened();
    }

    private void ClosePanel(bool deactivated)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"panel.close deactivated={deactivated}");
        if (dismissing)
            return;
        if (deactivated)
            lastDeactivationHide = DateTime.UtcNow;
        entranceStoryboard?.Stop();
        entranceStoryboard = null;
        WindowRoot.Opacity = 1;
        WindowRoot.RenderTransform = null;
        if (!AnimationsEnabled)
        {
            appWindow.Hide();
            return;
        }
        dismissing = true;
        var transform = new TranslateTransform();
        WindowRoot.RenderTransform = transform;
        var duration = new Duration(TimeSpan.FromMilliseconds(160));
        var fade = new DoubleAnimation { To = 0, Duration = duration };
        var slide = new DoubleAnimation { To = GetPrimaryTaskbarLayout().Edge == TaskbarTop ? -16 : 16, Duration = duration };
        Storyboard.SetTarget(fade, WindowRoot);
        Storyboard.SetTargetProperty(fade, "Opacity");
        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "Y");
        var storyboard = new Storyboard();
        storyboard.Children.Add(fade);
        storyboard.Children.Add(slide);
        dismissStoryboard = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (dismissStoryboard != storyboard)
                return;
            appWindow.Hide();
            dismissing = false;
            dismissStoryboard = null;
            WindowRoot.Opacity = 1;
            WindowRoot.RenderTransform = null;
        };
        storyboard.Begin();
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"panel.activation state={args.WindowActivationState}");
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            if (DebugTrace.Enabled)
                DebugTrace.Write("timer.deactivation.stop");
            deactivationTimer.Stop();
            if (DebugTrace.Enabled)
                DebugTrace.Write("timer.deactivation.start ms=50");
            deactivationTimer.Start();
        }
        else
        {
            if (DebugTrace.Enabled)
                DebugTrace.Write("timer.deactivation.stop");
            deactivationTimer.Stop();
            LittleHearts.Views.AvatarPickerView.EmojiPanelOpen = false;
        }
    }

    private void OnDeactivationTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (DebugTrace.Enabled)
            DebugTrace.Write($"timer.deactivation.fire keepOpen={keepOpen} visible={appWindow.IsVisible} emoji={LittleHearts.Views.AvatarPickerView.EmojiPanelOpen}");
        if (!keepOpen && appWindow.IsVisible && !LittleHearts.Views.AvatarPickerView.EmojiPanelOpen)
            ClosePanel(true);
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

    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);
    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc callback, UIntPtr id, UIntPtr data);
    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc callback, UIntPtr id);
    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam);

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
