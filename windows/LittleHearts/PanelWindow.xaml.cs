using LittleHearts.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class PanelWindow : Window
{
    private const double PanelWidth = 380;
    private readonly CoupleClient client;
    private readonly AppWindow appWindow;
    private readonly DispatcherQueueTimer deactivationTimer;
    private readonly bool keepOpen;

    public PanelWindow(CoupleClient client, string logPath, bool keepOpen = false)
    {
        InitializeComponent();
        this.client = client;
        this.keepOpen = keepOpen;
        Title = "Little Hearts";
        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsAlwaysOnTop = true;
        }

        UnpairedViewControl.Initialize(client, logPath);
        PairingViewControl.Initialize(client);
        PairedViewControl.Initialize(client, logPath);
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
        ResizeToContent();
        PositionNearCursor();
    }

    private void RefreshViews()
    {
        UnpairedViewControl.Update();
        PairingViewControl.Update();
        PairedViewControl.Update();

        UnpairedViewControl.Visibility = Visibility.Collapsed;
        PairingViewControl.Visibility = Visibility.Collapsed;
        PairedViewControl.Visibility = Visibility.Collapsed;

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

    public void ShowUnlinkConfirmation()
    {
        if (client.State != ClientState.Paired)
        {
            return;
        }

        PairedViewControl.BeginUnlinkConfirmation();
        OpenPanel();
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

        PositionNearCursor();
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

    private void ResizeToContent()
    {
        var windowHandle = WindowNative.GetWindowHandle(this);
        var dpi = GetDpiForWindow(windowHandle);
        var scale = dpi == 0 ? 1 : dpi / 96.0;
        var workArea = GetCursorMonitorWorkArea();
        var widthDip = Math.Min(PanelWidth, Math.Max(1, workArea.Width / scale));
        var maxHeightDip = Math.Max(1, workArea.Height / scale);

        PanelScroller.Width = widthDip;
        PanelScroller.MaxHeight = maxHeightDip;
        ContentRoot.Width = widthDip;
        ContentRoot.Measure(new Windows.Foundation.Size(widthDip, double.PositiveInfinity));

        var heightDip = Math.Min(Math.Ceiling(ContentRoot.DesiredSize.Height), maxHeightDip);
        var widthPixels = Math.Max(1, (int)Math.Ceiling(widthDip * scale));
        var heightPixels = Math.Max(1, (int)Math.Ceiling(heightDip * scale));

        appWindow.ResizeClient(new SizeInt32(widthPixels, heightPixels));
    }

    private void PositionNearCursor()
    {
        if (!GetCursorPos(out var cursor))
        {
            return;
        }

        var monitor = MonitorFromPoint(cursor, 2);
        var monitorInfo = new MonitorInfo
        {
            Size = Marshal.SizeOf<MonitorInfo>()
        };

        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref monitorInfo))
        {
            return;
        }

        appWindow.Move(new PointInt32(monitorInfo.Work.Left, monitorInfo.Work.Top));

        var width = appWindow.Size.Width;
        var height = appWindow.Size.Height;
        var work = monitorInfo.Work;
        var x = cursor.X - width + 12;
        var y = cursor.Y - height - 12;

        if (cursor.Y < work.Top)
        {
            y = work.Top;
        }
        else if (cursor.Y >= work.Bottom)
        {
            y = work.Bottom - height;
        }

        if (cursor.X < work.Left)
        {
            x = work.Left;
        }
        else if (cursor.X >= work.Right)
        {
            x = work.Right - width;
        }

        x = Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - width));
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - height));

        appWindow.Move(new PointInt32(x, y));
    }

    private NativeRect GetCursorMonitorWorkArea()
    {
        if (GetCursorPos(out var cursor))
        {
            var monitor = MonitorFromPoint(cursor, 2);
            var monitorInfo = new MonitorInfo
            {
                Size = Marshal.SizeOf<MonitorInfo>()
            };

            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref monitorInfo))
            {
                return monitorInfo.Work;
            }
        }

        var fallback = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;

        return new NativeRect
        {
            Left = fallback.X,
            Top = fallback.Y,
            Right = fallback.X + fallback.Width,
            Bottom = fallback.Y + fallback.Height
        };
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo monitorInfo);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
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
