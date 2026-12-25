using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace LittleHearts;

// Diagnostic metadata only. All entry points are inert unless explicitly enabled.
internal static class DebugTrace
{
    internal static readonly bool Enabled = Environment.GetEnvironmentVariable("LITTLEHEARTS_DEBUG") == "1";
    private static readonly object Gate = new();
    private static string? path;
    private static readonly List<nint> hooks = new();
    private static readonly Dictionary<nint, string> windows = new();
    private static readonly WinEventProc callback = OnWindowEvent;
    private static Microsoft.UI.Dispatching.DispatcherQueueTimer? expiry;
    internal static void Initialize(string directory)
    {
        if (!Enabled)
            return;
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(directory);
                path = Path.Combine(directory, "debug.log");
            }
            Write("debug.start");
        }
        catch { }
    }
    internal static void Write(string metadata)
    {
        if (!Enabled)
            return;
        try
        {
            lock (Gate)
            {
                if (path != null)
                    File.AppendAllText(path, $"{DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} tid={Environment.CurrentManagedThreadId} {metadata}{Environment.NewLine}");
            }
        }
        catch { }
    }
    internal static void Watch(FrameworkElement element, string label)
    {
        if (!Enabled)
            return;
        element.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => Write(label + ".pointer.pressed")), true);
        element.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => Write(label + ".pointer.released")), true);
        element.GotFocus += (_, _) => Write(label + ".focus.got");
        element.LostFocus += (_, _) => Write(label + ".focus.lost");
        if (element is Button button)
            button.Click += (_, _) => Write(label + ".click");
    }
    internal static void Physical(string action)
    {
        if (!Enabled)
            return;
        try
        {
            Write($"send.{action}.physical mouseLeft={(GetAsyncKeyState(1) & 0x8000) != 0} mouseRight={(GetAsyncKeyState(2) & 0x8000) != 0} winLeft={(GetAsyncKeyState(0x5b) & 0x8000) != 0} winRight={(GetAsyncKeyState(0x5c) & 0x8000) != 0}");
        }
        catch { }
    }
    // Called on the UI thread: out-of-context callbacks are delivered by its message loop.
    internal static void ObserveWindows()
    {
        if (!Enabled)
            return;
        try
        {
            if (hooks.Count == 0)
            {
                foreach (uint code in new uint[] { 3, 0x8005, 0x8002, 0x8003, 0x8017, 0x8018, 0x8001 })
                {
                    var hook = SetWinEventHook(code, code, 0, callback, 0, 0, 0);
                    if (hook != 0)
                        hooks.Add(hook);
                    Write($"hook.install event=0x{code:X} success={hook != 0}");
                }
            }
            EnumWindows((window, _) => { OnWindowEvent(0, 0, window, 0, 0, 0, 0); return true; }, 0);
            expiry ??= Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
            expiry.Stop();
            expiry.Interval = TimeSpan.FromSeconds(12);
            expiry.IsRepeating = false;
            expiry.Tick -= Expire;
            expiry.Tick += Expire;
            Write("timer.windowObservation.start ms=12000");
            expiry.Start();
        }
        catch { }
    }
    private static void Expire(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        Write("timer.windowObservation.fire");
        try
        {
            foreach (var hook in hooks)
                UnhookWinEvent(hook);
            hooks.Clear();
            windows.Clear();
        }
        catch { }
    }
    private static void OnWindowEvent(nint hook, uint code, nint window, int objectId, int childId, uint thread, uint time)
    {
        try
        {
            if (window == 0)
                return;
            if (code == 0x8001 && windows.Remove(window, out var previous))
            {
                Write($"winevent event=0x{code:X} hwnd=0x{window:X} nativeTime={time} cached=true {previous}");
                return;
            }
            if (GetAncestor(window, 2) != window)
                return;
            GetWindowThreadProcessId(window, out var pid);
            var process = "unavailable";
            try
            {
                using var p = Process.GetProcessById((int)pid);
                process = p.ProcessName;
            }
            catch { }
            var cls = new StringBuilder(256);
            GetClassName(window, cls, cls.Capacity);
            GetWindowRect(window, out var r);
            var metadata = $"process={process} class={cls} rect={r.Left},{r.Top},{r.Right - r.Left},{r.Bottom - r.Top}";
            windows[window] = metadata;
            Write($"winevent event=0x{code:X} hwnd=0x{window:X} object={objectId} child={childId} nativeTime={time} {metadata}");
        }
        catch { }
    }
    private delegate bool EnumProc(nint window, nint data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint data);
    private delegate void WinEventProc(nint hook, uint code, nint window, int objectId, int childId, uint thread, uint time);
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder value, int count);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
}
