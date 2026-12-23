using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace HeightSpike;

public sealed class Panel : Window
{
    private const double PanelWidth = 380;
    private const double MinimumHeight = 160;
    private const double PanelMargin = 8;
    private const uint AppBarGetTaskbarPosition = 0x00000005;
    private const uint MonitorDefaultToNearest = 2;
    private const uint TaskbarLeft = 0;
    private const uint TaskbarTop = 1;
    private const double TransitionMilliseconds = 250;

    public static Panel? Instance;
    public bool Slow;

    private readonly Frame frame = new();
    private readonly TitleBar title = new() { IsBackButtonVisible = true };
    private readonly AppWindow appWindow;
    private readonly IntPtr hwnd;
    private readonly Grid root = new();
    private readonly Grid measurementHost = new()
    {
        Opacity = 0,
        IsHitTestVisible = false,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    };
    private readonly Grid panelSurface = new();
    private readonly SystemBackdropElement panelBackdrop = new() { CornerRadius = new CornerRadius(8) };
    private readonly Grid chrome = new();
    private readonly RowDefinition titleRow = new() { Height = GridLength.Auto };
    private readonly RowDefinition frameRow = new() { Height = new GridLength(1, GridUnitType.Star) };
    private readonly SubclassProc subclassProc;
    private readonly Dictionary<Type, double> measuredBodyHeights = new();

    private int mode = 1;
    private int generation;
    private bool resizeQueued;
    private bool startupMeasurementsQueued;
    private bool startupMeasurementsReady;
    private bool panelHeightUpdateQueued;
    private bool mode4RefreshPending;
    private bool resetting;
    private bool sizingByUser;
    private SizeInt32? userSize;
    private Grid? measuredContent;
    private double panelHeight;
    private double panelHostHeight;
    private double maximumMeasuredPageHeight;
    private double titleHeight;
    private double pendingPanelHeight;
    private AnimationKind animationKind;
    private double animationStart;
    private double animationEnd;
    private long animationTime;
    private double animationDuration;
    private Mode2Transition? mode2Transition;
    private Mode4Transition? mode4Transition;

    private enum AnimationKind { None, Panel, Window }
    private sealed record Mode2Transition(int Ticket, Type PageType, double TargetHeight, SpikePage? Page = null);
    private sealed record Mode4Transition(int Ticket, Type PageType, double TargetHeight, double BodyHeight, SpikePage? Page = null);

    public Panel()
    {
        Instance = this;
        Title = "Little Hearts";
        hwnd = WindowNative.GetWindowHandle(this);
        appWindow = AppWindow.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd));
        subclassProc = WindowSubclass;
        _ = SetWindowSubclass(hwnd, subclassProc, UIntPtr.Zero, UIntPtr.Zero);
        appWindow.Changed += OnAppWindowChanged;
        Closed += (_, _) => _ = RemoveWindowSubclass(hwnd, subclassProc, UIntPtr.Zero);

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(true, false);
            presenter.IsResizable = true;
            presenter.IsMaximizable = false;
            presenter.IsAlwaysOnTop = true;
        }

        var cornerPreference = 2;
        _ = DwmSetWindowAttribute(hwnd, 33, ref cornerPreference, sizeof(int));
        SystemBackdrop = new MicaBackdrop();

        root.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        panelSurface.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        panelSurface.Children.Add(panelBackdrop);
        panelSurface.Children.Add(chrome);
        chrome.RowDefinitions.Add(titleRow);
        chrome.RowDefinitions.Add(frameRow);
        chrome.Children.Add(title);
        Grid.SetRow(frame, 1);
        chrome.Children.Add(frame);
        root.Children.Add(panelSurface);
        root.Children.Add(measurementHost);
        Content = root;
        root.Loaded += OnRootLoaded;

        title.BackRequested += (_, _) => Back();
        frame.Navigated += OnNavigated;
        frame.Navigate(typeof(MainPage));
        PositionAndFit();

        Activated += (_, args) =>
        {
            if (mode == 3 && args.WindowActivationState == WindowActivationState.Deactivated)
                appWindow.Hide();
        };
        CompositionTarget.Rendering += OnRendering;
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering -= OnRendering;
            Instance = null;
        };
    }

    private double Scale
    {
        get
        {
            var dpi = GetDpiForWindow(hwnd);
            return (dpi == 0 ? 96 : dpi) / 96.0;
        }
    }

    private SizeInt32 FrameSize()
    {
        _ = GetClientRect(hwnd, out var client);
        return new SizeInt32(appWindow.Size.Width - client.Right, appWindow.Size.Height - client.Bottom);
    }

    private void SetMinimumSize(uint dpi)
    {
        if (appWindow.Presenter is not OverlappedPresenter presenter) return;
        var frameSize = FrameSize();
        var scale = dpi / 96.0;
        presenter.PreferredMinimumWidth = (int)Math.Ceiling(PanelWidth * scale) + frameSize.Width;
        presenter.PreferredMinimumHeight = (int)Math.Ceiling(MinimumHeight * scale) + frameSize.Height;
    }

    private double MeasureBodyHeight(SpikePage page, double widthDip)
    {
        page.Body.Measure(new Windows.Foundation.Size(widthDip, double.PositiveInfinity));
        return page.Body.DesiredSize.Height;
    }

    private double MeasureTitleHeight(double widthDip)
    {
        var visibility = title.Visibility;
        title.Visibility = Visibility.Visible;
        title.Measure(new Windows.Foundation.Size(widthDip, double.PositiveInfinity));
        var height = title.DesiredSize.Height;
        title.Visibility = visibility;
        return height;
    }

    private double CachedBodyHeight(SpikePage page)
    {
        return measuredBodyHeights.TryGetValue(page.GetType(), out var height)
            ? height
            : Math.Max(300, page.Body.DesiredSize.Height);
    }

    private double DesiredHeight(SpikePage page, bool includeTitle)
    {
        return CachedBodyHeight(page) + (includeTitle ? titleHeight : 0);
    }

    private double DestinationBodyHeight(Type pageType)
    {
        return measuredBodyHeights.TryGetValue(pageType, out var height) ? height : 300;
    }

    private double ContentHeight(SpikePage page, int width, uint dpi, NativeRect work, bool includeTitle)
    {
        var scale = dpi / 96.0;
        var body = CachedBodyHeight(page);
        var title = includeTitle ? titleHeight : 0.0;
        return Math.Clamp(body + title, Math.Min(work.Height / scale, MinimumHeight), work.Height / scale);
    }

    private int DesiredWindowHeight(SpikePage page, bool includeTitle)
    {
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var frameSize = FrameSize();
        var dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        var work = new NativeRect { Left = area.X, Top = area.Y, Right = area.X + area.Width, Bottom = area.Y + area.Height };
        var content = ContentHeight(page, appWindow.Size.Width - frameSize.Width, dpi, work, includeTitle);
        return Math.Min(work.Height, (int)Math.Ceiling(content * dpi / 96.0) + frameSize.Height);
    }

    private int WindowHeightForContent(double contentDip)
    {
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        var frameSize = FrameSize();
        var clamped = Math.Clamp(contentDip, Math.Min(area.Height / (dpi / 96.0), MinimumHeight), area.Height / (dpi / 96.0));
        return Math.Min(area.Height, (int)Math.Ceiling(clamped * dpi / 96.0) + frameSize.Height);
    }

    private SpikePage CreatePage(Type type) => (SpikePage)Activator.CreateInstance(type)!;

    private void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        if (startupMeasurementsQueued || startupMeasurementsReady) return;
        startupMeasurementsQueued = true;
        DispatcherQueue.TryEnqueue(MeasureStartupPages);
    }

    private void MeasureStartupPages()
    {
        startupMeasurementsQueued = false;
        if (startupMeasurementsReady) return;

        var widthDip = CurrentWidthDip();
        var workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        measurementHost.Width = widthDip;
        measurementHost.Height = Math.Max(1, workArea.Height / Scale);
        titleHeight = MeasureTitleHeight(widthDip);
        maximumMeasuredPageHeight = 0;
        foreach (var type in new[] { typeof(MainPage), typeof(SettingsPage), typeof(AvatarPage) })
        {
            var sample = CreatePage(type);
            if (sample is SettingsPage settings) settings.AboutSection.IsExpanded = true;
            measurementHost.Children.Clear();
            measurementHost.Children.Add(sample);
            root.UpdateLayout();
            var bodyHeight = MeasureBodyHeight(sample, widthDip);
            measuredBodyHeights[type] = bodyHeight;
            maximumMeasuredPageHeight = Math.Max(maximumMeasuredPageHeight, bodyHeight + titleHeight);
        }
        measurementHost.Children.Clear();
        startupMeasurementsReady = true;
        if (mode == 3)
        {
            panelHostHeight = maximumMeasuredPageHeight;
            ResizeMode3Host();
        }
        QueueContentResize();
    }

    private double CurrentWidthDip()
    {
        var frameSize = FrameSize();
        return Math.Max(1, (appWindow.Size.Width - frameSize.Width) / Scale);
    }

    private double RefreshPageHeight(SpikePage page)
    {
        if (!startupMeasurementsReady)
            return DesiredHeight(page, frame.CanGoBack);
        if (mode == 4 && animationKind == AnimationKind.Window)
        {
            mode4RefreshPending = true;
            return DesiredHeight(page, frame.CanGoBack);
        }

        var height = MeasureBodyHeight(page, CurrentWidthDip());
        measuredBodyHeights[page.GetType()] = height;
        if (mode == 3)
        {
            panelHostHeight = Math.Max(maximumMeasuredPageHeight, height + (frame.CanGoBack ? titleHeight : 0));
            ResizeMode3Host();
        }
        return height + (frame.CanGoBack ? titleHeight : 0);
    }

    private void ConfigureModeWindow()
    {
        if (appWindow.Presenter is OverlappedPresenter presenter)
            presenter.SetBorderAndTitleBar(mode != 3, false);

        if (mode == 3)
        {
            SystemBackdrop = new TransparentSystemBackdrop();
            panelBackdrop.SystemBackdrop = new DesktopAcrylicBackdrop();
        }
        else
        {
            _ = SetWindowRgn(hwnd, IntPtr.Zero, true);
            panelBackdrop.SystemBackdrop = null;
            SystemBackdrop = new MicaBackdrop();
        }

        root.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        panelSurface.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        panelSurface.VerticalAlignment = mode == 3 ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
        panelSurface.Height = double.NaN;
        chrome.Height = double.NaN;
        chrome.VerticalAlignment = VerticalAlignment.Stretch;
        frame.Height = double.NaN;
        frame.VerticalAlignment = VerticalAlignment.Stretch;
        ApplyPanelRegion();
    }

    public void SetMode(int value)
    {
        if (value is < 1 or > 4) return;
        mode = value;
        generation++;
        userSize = null;
        animationKind = AnimationKind.None;
        mode2Transition = null;
        mode4Transition = null;
        resetting = true;

        frame.BackStack.Clear();
        frame.Navigate(typeof(MainPage), null, new SuppressNavigationTransitionInfo());
        frame.BackStack.Clear();
        ConfigureModeWindow();
        resetting = false;
        title.Visibility = Visibility.Collapsed;

        PositionAndFit();
        if (mode == 3)
        {
            if (startupMeasurementsReady)
            {
                panelHostHeight = Math.Max(panelHostHeight, maximumMeasuredPageHeight);
                panelHeight = DesiredHeight((SpikePage)frame.Content!, false);
                ResizeMode3Host();
                SetPanelHeight(panelHeight);
            }
        }

        if (!appWindow.IsVisible) appWindow.Show();
        Activate();
        QueueContentResize();
    }

    private void PositionAndFit()
    {
        var layout = GetPrimaryTaskbarLayout();
        var dpi = GetDpiForWindow(hwnd);
        layout = layout with { Dpi = dpi == 0 ? 96u : dpi };
        SetMinimumSize(layout.Dpi);
        var work = layout.WorkArea;
        var frameSize = FrameSize();
        var width = Math.Min(work.Width, userSize?.Width ?? (int)Math.Ceiling(PanelWidth * layout.Dpi / 96.0) + frameSize.Width);
        var page = frame.Content as SpikePage;
        var height = Math.Min(work.Height, (page is null ? (int)(300 * layout.Dpi / 96.0) : DesiredWindowHeight(page, frame.CanGoBack)));
        var margin = (int)Math.Ceiling(PanelMargin * layout.Dpi / 96.0);
        var x = layout.Edge == TaskbarLeft ? work.Left + margin - frameSize.Width / 2 : work.Right - width - margin + frameSize.Width / 2;
        var y = layout.Edge == TaskbarTop ? work.Top + margin : work.Bottom - height - margin + frameSize.Height;
        appWindow.MoveAndResize(new RectInt32(
            Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width)),
            Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height)), width, height));
        if (mode == 3 && startupMeasurementsReady)
        {
            panelHeight = page is null ? height / Scale : DesiredHeight(page, frame.CanGoBack);
            panelHostHeight = Math.Max(panelHostHeight, maximumMeasuredPageHeight);
            ResizeMode3Host();
            SetPanelHeight(panelHeight);
        }
    }

    private void ResizeAndPreserveBottom(int height)
    {
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        height = Math.Clamp(height, 1, area.Height);
        var bottom = appWindow.Position.Y + appWindow.Size.Height;
        var y = Math.Clamp(bottom - height, area.Y, area.Y + area.Height - height);
        if (appWindow.Size.Height != height)
            appWindow.MoveAndResize(new RectInt32(appWindow.Position.X, y, appWindow.Size.Width, height));
    }

    // Mode 1 follows PanelWindow.OnNavigated -> QueueContentResize -> FitContent.
    private void FitContent()
    {
        if (mode == 1 && userSize is not null || frame.Content is not SpikePage page) return;
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var work = new NativeRect { Left = area.X, Top = area.Y, Right = area.X + area.Width, Bottom = area.Y + area.Height };
        var dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        SetMinimumSize(dpi);
        var frameSize = FrameSize();
        var width = appWindow.Size.Width;
        var height = Math.Min(work.Height, (int)Math.Ceiling(ContentHeight(page, width - frameSize.Width, dpi, work, frame.CanGoBack) * dpi / 96.0) + frameSize.Height);
        var bottom = appWindow.Position.Y + appWindow.Size.Height;
        var y = Math.Clamp(bottom - height, work.Top, Math.Max(work.Top, work.Bottom - height));
        if (height != appWindow.Size.Height)
            appWindow.MoveAndResize(new RectInt32(appWindow.Position.X, y, width, height));
    }

    private void QueueContentResize()
    {
        if (resizeQueued) return;
        resizeQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            resizeQueued = false;
            if (!startupMeasurementsReady || frame.Content is not SpikePage page || !appWindow.IsVisible || resetting) return;
            var target = RefreshPageHeight(page);
            if (mode == 1 && userSize is not null) return;
            switch (mode)
            {
                case 1:
                    FitContent();
                    break;
                case 2:
                    if (mode2Transition is { Page: not null } pending && pending.Page == page)
                    {
                        mode2Transition = pending with { TargetHeight = target };
                        if (target > appWindow.Size.Height / Scale) ResizeAndPreserveBottom(DesiredWindowHeight(page, frame.CanGoBack));
                    }
                    else FitContent();
                    break;
                case 3:
                    ResizeMode3Host();
                    AnimatePanelTo(target);
                    break;
                case 4:
                    var bodyHeight = DestinationBodyHeight(page.GetType());
                    target = bodyHeight + (frame.CanGoBack ? titleHeight : 0);
                    if (mode4Transition is { } transition && transition.Page == page)
                        mode4Transition = transition with { TargetHeight = target, BodyHeight = bodyHeight };
                    PrepareMode4Layout(page, target, bodyHeight);
                    AnimateWindowTo(DesiredWindowHeight(page, frame.CanGoBack));
                    break;
            }
        });
    }

    private void OnNavigated(object sender, Microsoft.UI.Xaml.Navigation.NavigationEventArgs args)
    {
        title.Visibility = frame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
        if (measuredContent is not null) measuredContent.SizeChanged -= OnPageBodySizeChanged;
        measuredContent = (args.Content as SpikePage)?.Body;
        if (measuredContent is not null) measuredContent.SizeChanged += OnPageBodySizeChanged;

        if (!resetting && args.Content is SpikePage page)
        {
            if (mode == 2 && mode2Transition is { } mode2 && mode2.PageType == page.GetType())
            {
                mode2 = mode2 with { Page = page };
                mode2Transition = mode2;
                _ = FinishMode2Transition(mode2);
            }
            if (mode == 4 && mode4Transition is { } mode4 && mode4.PageType == page.GetType())
            {
                mode4Transition = mode4 with { Page = page };
            }
        }
        QueueContentResize();
    }

    private void OnPageBodySizeChanged(object sender, SizeChangedEventArgs args) => QueueContentResize();

    public void ContentChanged() => QueueContentResize();

    public void Navigate(Type pageType, bool drill)
    {
        var ticket = ++generation;
        animationKind = AnimationKind.None;
        mode2Transition = null;
        mode4Transition = null;
        var targetDip = DestinationBodyHeight(pageType) + titleHeight;
        var targetPixels = WindowHeightForContent(targetDip);
        var targetBody = DestinationBodyHeight(pageType);

        if (mode == 2)
        {
            if (targetPixels > appWindow.Size.Height) ResizeAndPreserveBottom(targetPixels);
            var transition = new Mode2Transition(ticket, pageType, targetDip);
            mode2Transition = transition;
            frame.Navigate(pageType, null, drill
                ? new DrillInNavigationTransitionInfo()
                : new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
        }
        else if (mode == 4)
        {
            var transition = new Mode4Transition(ticket, pageType, targetDip, targetBody);
            mode4Transition = transition;
            frame.Navigate(pageType, null, drill
                ? new DrillInNavigationTransitionInfo()
                : new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
        }
        else
        {
            frame.Navigate(pageType, null, drill
                ? new DrillInNavigationTransitionInfo()
                : new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
            if (mode == 3) QueueContentResize();
        }

        if (mode == 1) QueueContentResize();
    }

    private void Back()
    {
        if (!frame.CanGoBack) return;
        var ticket = ++generation;
        animationKind = AnimationKind.None;
        mode2Transition = null;
        mode4Transition = null;
        var entry = frame.BackStack.Last();
        var includeTitle = frame.BackStack.Count > 1;
        var targetDip = DestinationBodyHeight(entry.SourcePageType) + (includeTitle ? titleHeight : 0);
        var targetPixels = WindowHeightForContent(targetDip);
        var targetBody = DestinationBodyHeight(entry.SourcePageType);

        if (mode == 2)
        {
            if (targetPixels > appWindow.Size.Height) ResizeAndPreserveBottom(targetPixels);
            mode2Transition = new Mode2Transition(ticket, entry.SourcePageType, targetDip);
            frame.GoBack();
        }
        else if (mode == 4)
        {
            mode4Transition = new Mode4Transition(ticket, entry.SourcePageType, targetDip, targetBody);
            frame.GoBack();
        }
        else
        {
            frame.GoBack();
            if (mode == 3) QueueContentResize();
        }
        if (mode == 1) QueueContentResize();
    }

    private async Task FinishMode2Transition(Mode2Transition transition)
    {
        if (transition.Page is not { } page) return;
        if (!page.IsLoaded)
        {
            var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            RoutedEventHandler handler = (_, _) => loaded.TrySetResult();
            page.Loaded += handler;
            if (page.IsLoaded) loaded.TrySetResult();
            await loaded.Task;
            page.Loaded -= handler;
        }

        var duration = DurationMilliseconds;
        if (duration > 0) await Task.Delay((int)duration);
        if (transition.Ticket != generation || mode != 2 || !ReferenceEquals(frame.Content, page)) return;
        ResizeAndPreserveBottom(DesiredWindowHeight(page, frame.CanGoBack));
        mode2Transition = null;
    }

    private void PrepareMode4Layout(SpikePage page, double targetHeight, double bodyHeight)
    {
        title.Visibility = frame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
        page.Body.Height = bodyHeight;
        chrome.Height = targetHeight;
        chrome.VerticalAlignment = VerticalAlignment.Bottom;
        frame.VerticalAlignment = VerticalAlignment.Stretch;
        frame.Height = double.NaN;
    }

    private double DurationMilliseconds =>
        new Windows.UI.ViewManagement.UISettings().AnimationsEnabled
            ? TransitionMilliseconds * (Slow ? 4 : 1)
            : 0;

    private void AnimatePanelTo(double height)
    {
        panelHeight = Math.Max(1, panelHeight);
        StartAnimation(AnimationKind.Panel, panelHeight, height);
    }

    private void AnimateWindowTo(int height) => StartAnimation(AnimationKind.Window, appWindow.Size.Height, height);

    private void StartAnimation(AnimationKind kind, double current, double target)
    {
        var duration = DurationMilliseconds;
        if (duration <= 0 || Math.Abs(current - target) < 0.5)
        {
            animationKind = AnimationKind.None;
            if (kind == AnimationKind.Panel) SetPanelHeight(target);
            else if (kind == AnimationKind.Window) ResizeAndPreserveBottom((int)Math.Round(target));
            if (kind == AnimationKind.Window) ResetMode4ChromeIfComplete();
            return;
        }

        animationKind = kind;
        animationStart = current;
        animationEnd = target;
        animationTime = Stopwatch.GetTimestamp();
        animationDuration = duration;
    }

    private void OnRendering(object? sender, object args)
    {
        if (animationKind == AnimationKind.None) return;
        var t = Math.Min(1, Stopwatch.GetElapsedTime(animationTime).TotalMilliseconds / animationDuration);
        var eased = 1 - Math.Pow(1 - t, 3);
        var value = animationStart + (animationEnd - animationStart) * eased;
        if (animationKind == AnimationKind.Panel) QueuePanelHeight(value);
        else ResizeAndPreserveBottom((int)Math.Round(value));

        if (t >= 1)
        {
            var ended = animationKind;
            animationKind = AnimationKind.None;
            if (ended == AnimationKind.Window) DispatcherQueue.TryEnqueue(ResetMode4ChromeIfComplete);
        }
    }

    private void QueuePanelHeight(double height)
    {
        pendingPanelHeight = height;
        if (panelHeightUpdateQueued) return;
        panelHeightUpdateQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            panelHeightUpdateQueued = false;
            SetPanelHeight(pendingPanelHeight);
        });
    }

    private void ResetMode4ChromeIfComplete()
    {
        if (mode != 4 || animationKind != AnimationKind.None || frame.Content is not SpikePage page) return;
        page.Body.Height = double.NaN;
        chrome.Height = double.NaN;
        chrome.VerticalAlignment = VerticalAlignment.Stretch;
        frame.Height = double.NaN;
        frame.VerticalAlignment = VerticalAlignment.Stretch;
        mode4Transition = null;
        var refresh = mode4RefreshPending;
        mode4RefreshPending = false;
        if (refresh) QueueContentResize();
    }

    private void ResizeMode3Host()
    {
        if (mode != 3) return;
        var frameSize = FrameSize();
        var hostPixels = (int)Math.Ceiling(panelHostHeight * Scale) + frameSize.Height;
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        hostPixels = Math.Clamp(hostPixels, 1, area.Height);
        var currentBottom = appWindow.Position.Y + appWindow.Size.Height;
        var y = Math.Clamp(currentBottom - hostPixels, area.Y, area.Y + area.Height - hostPixels);
        if (appWindow.Size.Height != hostPixels)
            appWindow.MoveAndResize(new RectInt32(appWindow.Position.X, y, appWindow.Size.Width, hostPixels));
        panelSurface.Height = Math.Max(1, hostPixels - frameSize.Height) / Scale;
        panelSurface.VerticalAlignment = VerticalAlignment.Bottom;
        ApplyPanelRegion();
    }

    private void SetPanelHeight(double height)
    {
        panelHeight = Math.Clamp(height, 1, Math.Max(1, panelHostHeight));
        panelSurface.Height = panelHeight;
        ApplyPanelRegion();
    }

    private void ApplyPanelRegion()
    {
        if (mode != 3 || appWindow.Size.Width <= 0 || appWindow.Size.Height <= 0) return;
        var visibleHeight = Math.Clamp((int)Math.Ceiling(panelHeight * Scale), 1, appWindow.Size.Height);
        var radius = Math.Max(1, (int)Math.Ceiling(8 * Scale));
        var region = CreateRoundRectRgn(0, appWindow.Size.Height - visibleHeight, appWindow.Size.Width, appWindow.Size.Height, radius * 2, radius * 2);
        if (region == IntPtr.Zero) return;
        if (SetWindowRgn(hwnd, region, true) == 0) _ = DeleteObject(region);
    }

    private TaskbarLayout GetPrimaryTaskbarLayout()
    {
        var taskbar = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        if (SHAppBarMessage(AppBarGetTaskbarPosition, ref taskbar) != UIntPtr.Zero)
        {
            var monitor = MonitorFromRect(ref taskbar.Rect, MonitorDefaultToNearest);
            var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref monitorInfo))
                return new TaskbarLayout(monitorInfo.Work, taskbar.Edge);
        }

        var fallback = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        return new TaskbarLayout(new NativeRect
        {
            Left = fallback.X,
            Top = fallback.Y,
            Right = fallback.X + fallback.Width,
            Bottom = fallback.Y + fallback.Height
        }, 3);
    }

    private sealed record TaskbarLayout(NativeRect WorkArea, uint Edge)
    {
        public uint Dpi { get; init; } = 96;
    }

    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    private IntPtr WindowSubclass(IntPtr window, uint message, UIntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        const uint WmEnterSizeMove = 0x0231;
        const uint WmSizing = 0x0214;
        const uint WmExitSizeMove = 0x0232;
        if (message == WmEnterSizeMove) sizingByUser = false;
        if (message == WmSizing) sizingByUser = true;
        if (message == WmExitSizeMove && sizingByUser)
        {
            sizingByUser = false;
            userSize = appWindow.Size;
        }
        return DefSubclassProc(window, message, wParam, lParam);
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidSizeChange && sizingByUser) userSize = sender.Size;
    }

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
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc callback, UIntPtr id, UIntPtr data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc callback, UIntPtr id);
    [DllImport("comctl32.dll")] private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, UIntPtr wParam, IntPtr lParam);

    private sealed class TransparentSystemBackdrop : Microsoft.UI.Xaml.Media.SystemBackdrop
    {
        protected override void OnTargetConnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
        {
            base.OnTargetConnected(connectedTarget, xamlRoot);
            connectedTarget.SystemBackdrop = new Windows.UI.Composition.Compositor()
                .CreateColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        }

        protected override void OnTargetDisconnected(Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop disconnectedTarget)
        {
            disconnectedTarget.SystemBackdrop = null;
            base.OnTargetDisconnected(disconnectedTarget);
        }
    }

    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("shell32.dll")] private static extern UIntPtr SHAppBarMessage(uint message, ref AppBarData data);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo monitorInfo);
}
