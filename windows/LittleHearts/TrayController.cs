using LittleHearts.Core;
using H.NotifyIcon;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Input;

namespace LittleHearts;

public sealed class TrayController : IDisposable
{
    internal static readonly string BuildLabelSuffix = typeof(TrayController).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == "TrayQuitLabelSuffix")?.Value ?? "";

    private readonly TaskbarIcon icon;
    private readonly CoupleClient client;
    private readonly DispatcherQueue dispatcherQueue;
    private readonly Icon heartIcon;
    private readonly PanelWindow panel;
    private readonly Action quit;
    private MenuFlyoutItem? settingsItem;

    public TrayController(PanelWindow panel, CoupleClient client, string profile, Action quit)
    {
        this.client = client;
        this.panel = panel;
        this.quit = quit;
        dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        heartIcon = LoadTrayIcon();

        icon = new TaskbarIcon
        {
            Id = CreateIconId(profile),
            ToolTipText = profile == "default" ? WindowsBuildIdentity.Current.DisplayName : $"{WindowsBuildIdentity.Current.DisplayName} ({profile})",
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
        var quitLabel = $"Quit {WindowsBuildIdentity.Current.DisplayName}{BuildLabelSuffix}";
        menu.Items.Add(new MenuFlyoutItem
        {
            Text = "Open",
            Width = GetMenuWidth(quitLabel),
            // Open after the menu has closed, so it cannot take focus back.
            Command = new ActionCommand(() => dispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, panel.Open))
        });
        menu.Items.Add(settingsItem = new MenuFlyoutItem { Text = "Settings", Command = new ActionCommand(panel.ShowSettings) });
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
        settingsItem!.Visibility = client.State == ClientState.Paired ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Icon LoadTrayIcon()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "windows.ico");
        var dpi = GetDpiForSystem();
        var size = GetSystemMetricsForDpi(49, dpi); // SM_CXSMICON
        return new Icon(path, size, size);
    }

    public void Dispose()
    {
        client.Changed -= OnClientChanged;
        icon.Dispose();
        heartIcon.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);
}

internal sealed class ActionCommand(Action action) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add
        {
        }
        remove
        {
        }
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
