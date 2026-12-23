using LittleHearts.Core;
using H.NotifyIcon;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Input;

namespace LittleHearts;

public sealed class TrayController : IDisposable
{
    private static readonly string BuildLabelSuffix = typeof(TrayController).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == "TrayQuitLabelSuffix")?.Value ?? "";

    private readonly TaskbarIcon icon;
    private readonly CoupleClient client;
    private readonly DispatcherQueue dispatcherQueue;
    private readonly Icon heartIcon;
    private readonly PanelWindow panel;
    private readonly Action quit;
    private MenuFlyoutItem? unlinkItem;

    public TrayController(PanelWindow panel, CoupleClient client, string profile, Action quit)
    {
        this.client = client;
        this.panel = panel;
        this.quit = quit;
        dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        heartIcon = CreateHeartIcon();

        icon = new TaskbarIcon
        {
            Id = CreateIconId(profile),
            ToolTipText = profile == "default" ? "Little Hearts" : $"Little Hearts ({profile})",
            Icon = heartIcon,
            ContextMenuMode = ContextMenuMode.SecondWindow,
            NoLeftClickDelay = true,
            LeftClickCommand = new ActionCommand(panel.Toggle)
        };

        CreateMenu();
        client.Changed += OnClientChanged;
        UpdateMenu();
        icon.ForceCreate();
    }

    private static Guid CreateIconId(string profile)
    {
        var identity = $"{Environment.ProcessPath ?? AppContext.BaseDirectory}\n{profile}";
        return new Guid(MD5.HashData(Encoding.UTF8.GetBytes(identity)));
    }

    private void OnClientChanged()
    {
        dispatcherQueue.TryEnqueue(UpdateMenu);
    }

    // Built once: replacing ContextFlyout in SecondWindow mode lets H.NotifyIcon's window callback
    // be garbage collected, which ends the process.
    private void CreateMenu()
    {
        var menu = new MenuFlyout();
        var quitLabel = $"Quit Little Hearts{BuildLabelSuffix}";
        menu.Items.Add(new MenuFlyoutItem
        {
            Text = "Open",
            Width = GetMenuWidth(quitLabel),
            Command = new ActionCommand(panel.Open)
        });
        menu.Items.Add(unlinkItem = new MenuFlyoutItem { Text = "Settings", Command = new ActionCommand(panel.ShowSettings) });
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(new MenuFlyoutItem { Text = quitLabel, Command = new ActionCommand(quit) });
        icon.ContextFlyout = menu;
    }

    private static double GetMenuWidth(string text)
    {
        var measurement = new TextBlock
        {
            Text = text,
            FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Segoe UI"),
            FontSize = 14
        };
        measurement.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(Math.Max(240, measurement.DesiredSize.Width + 64));
    }

    private void UpdateMenu()
    {
        unlinkItem!.Visibility = Visibility.Visible;
    }

    private static Icon CreateHeartIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        using var heart = new GraphicsPath();
        using var outerPen = new Pen(Color.FromArgb(255, 65, 43, 54), 3.2f);
        using var innerPen = new Pen(Color.White, 1.2f);
        using var fill = new SolidBrush(Color.FromArgb(255, 222, 99, 137));

        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        heart.AddBezier(16, 29, 13, 26, 2, 20, 2, 12);
        heart.AddBezier(2, 12, 2, 4, 11, 1, 16, 9);
        heart.AddBezier(16, 9, 21, 1, 30, 4, 30, 12);
        heart.AddBezier(30, 12, 30, 20, 19, 26, 16, 29);
        heart.CloseFigure();

        graphics.FillPath(fill, heart);
        graphics.DrawPath(outerPen, heart);

        using var highlight = (GraphicsPath)heart.Clone();
        using var matrix = new Matrix();
        matrix.Scale(0.92f, 0.92f);
        matrix.Translate(1.3f, 1.1f);
        highlight.Transform(matrix);
        graphics.DrawPath(innerPen, highlight);

        var handle = bitmap.GetHicon();

        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    public void Dispose()
    {
        client.Changed -= OnClientChanged;
        icon.Dispose();
        heartIcon.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);
}

internal sealed class ActionCommand(Action action) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter)
    {
        return true;
    }

    public void Execute(object? parameter)
    {
        action();
    }
}
