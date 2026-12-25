using System.Text.Json;
using CommunityToolkit.WinUI.Controls;
using FluentIcons.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WidBar.SDK;
using LittleHearts.Core;

namespace WidBarWidget1.ExtensionApp;

public sealed class MainPlugin : WidgetPluginBase, IConfigurableWidgetPlugin, IWidgetFlyoutLifecycle
{
    private const string Avatar = "🐻";
    private WidgetSettings settings = new();
    private WidgetPreview? preview, sample;
    private void Log(string text)
    {
        try
        {
            if (Context != null)
                System.IO.File.AppendAllText(System.IO.Path.Combine(Context.DataDirectory, "widget.log"), $"{DateTime.Now:O} {text}\n");
        }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
    }
    private TextBlock? messageView, statusView;
    private bool isNew = true;
    private int count;
    private string message = "Thinking of you ♥";
    private DateTime timestamp = DateTime.Now;
    public override string Id => WindowsBuildIdentity.Current.WidBarPluginId;
    public override string Name => WindowsBuildIdentity.Current.DisplayName;
    public override int PreviewLogicalWidth => settings.Style == "Show message" && (isNew || !settings.HideTextAfterReading) && message.Length > 0 ? settings.Width : 56;
    public override int FlyoutWidth => 360;
    public override int FlyoutHeight => 340;
    private static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
    }
    public override async Task InitializeAsync(IWidgetContext context)
    {
        settings = WidgetSettings.FromJson(context.SettingsJson);
        await base.InitializeAsync(context);
        context.PreviewVisibilityChanged += VisibilityChanged;
    }
    public override UIElement CreatePreviewContent()
    {
        preview = new WidgetPreview(Avatar, Log);
        Log($"preview created width={PreviewLogicalWidth} thread={Environment.CurrentManagedThreadId}");
        Update();
        return preview;
    }
    public UIElement CreateSettingsContent(IWidgetSettingsContext context)
    {
        Log($"settings created thread={Environment.CurrentManagedThreadId} preview={preview != null}");
        var draft = WidgetSettings.FromJson(context.SettingsJson);
        var panel = new StackPanel { Spacing = 12, Padding = new Thickness(8) };
        sample = new WidgetPreview(Avatar, Log) { Width = draft.Width, Height = 40, HorizontalAlignment = HorizontalAlignment.Center };
        var size = new TextBlock { FontSize = 12, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] };
        var previewHeader = new Grid();
        previewHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        previewHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        previewHeader.Children.Add(new TextBlock { Text = "Live preview", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        Grid.SetColumn(size, 1);
        previewHeader.Children.Add(size);
        panel.Children.Add(new Border { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"], CornerRadius = new CornerRadius(8), Padding = new Thickness(16), Child = new StackPanel { Spacing = 12, Children = { previewHeader, new Border { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], CornerRadius = new CornerRadius(6), Padding = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Stretch, Child = sample } } } });
        panel.Children.Add(new TextBlock { Text = "Taskbar", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var styles = new ComboBox { MinWidth = 180 };
        styles.Items.Add("Show message");
        styles.Items.Add("Icon only");
        styles.Items.Add("None");
        styles.SelectedItem = draft.Style;
        var hide = new ToggleSwitch { IsOn = draft.HideTextAfterReading };
        var number = new NumberBox { Minimum = 120, Maximum = 320, Value = draft.Width, Width = 160, SmallChange = 4, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        var width = new SettingsCard { Header = "Width", Description = "Set the widget width in pixels.", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Resize, FontSize = 20 }, Content = number };
        var scrollStyle = new ComboBox { MinWidth = 180 };
        foreach (var option in new[] { "Steady", "Soft", "Loop" })
            scrollStyle.Items.Add(option);
        scrollStyle.SelectedItem = draft.ScrollStyle;
        var repeat = new ToggleSwitch { IsOn = draft.RepeatScroll };
        var scrollCard = new SettingsCard { Header = "Scroll style", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Resize, FontSize = 20 }, Content = scrollStyle };
        var repeatCard = new SettingsCard { Header = "Repeat scrolling", Description = "Scroll long messages again every few seconds", Content = repeat };
        var test = new Button { Content = "Test new message" };
        void Save() => Safe(() => { draft.Style = styles.SelectedItem?.ToString() ?? "Show message"; if (!double.IsNaN(number.Value)) draft.Width = Math.Clamp((int)Math.Round(number.Value), 120, 320); draft.HideTextAfterReading = hide.IsOn; draft.ScrollStyle = scrollStyle.SelectedItem?.ToString() ?? "Steady"; draft.RepeatScroll = repeat.IsOn; scrollCard.IsEnabled = repeatCard.IsEnabled = draft.Style == "Show message"; width.IsEnabled = draft.Style == "Show message"; width.Opacity = width.IsEnabled ? 1 : 0.5; sample.Width = draft.Style == "Show message" && (isNew || !draft.HideTextAfterReading) && message.Length > 0 ? draft.Width : 56; size.Text = $"{sample.Width} px wide"; sample.SetState(message, isNew, draft.Style, draft.HideTextAfterReading, draft.ScrollStyle, draft.RepeatScroll); context.SaveSettings(draft.ToJson()); context.RequestPreviewRefresh(); });
        styles.SelectionChanged += (_, _) => Save();
        number.ValueChanged += (_, _) => Save();
        hide.Toggled += (_, _) => Save();
        scrollStyle.SelectionChanged += (_, _) => Save();
        repeat.Toggled += (_, _) => Save();
        test.Click += (_, _) => Safe(() => { count++; message = count % 2 == 1 ? "Can’t wait to make more little memories together with you ♥" : "See you soon ♥"; timestamp = DateTime.Now; isNew = true; Log($"test message width={PreviewLogicalWidth} preview={preview != null}"); Update(true); Context?.RequestPreviewRefresh(); });
        panel.Children.Add(new SettingsCard { Header = "Viewing tier", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Grid, FontSize = 20 }, Content = styles });
        panel.Children.Add(width);
        panel.Children.Add(scrollCard);
        panel.Children.Add(repeatCard);
        panel.Children.Add(new SettingsCard { Header = "Hide text after reading", Content = hide });
        panel.Children.Add(new SettingsCard { Header = "Test new message", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Mail, FontSize = 20 }, Content = test });
        Save();
        return panel;
    }
    public override void OnSettingsDraftChanged(string json) => Safe(() => { settings = WidgetSettings.FromJson(json); Log($"draft changed width={PreviewLogicalWidth}"); Update(); Context?.RequestPreviewRefresh(); });
    public override UIElement CreateFlyoutContent()
    {
        var panel = new StackPanel { Padding = new Thickness(24), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = Avatar + "  Partner", FontSize = 20 });
        messageView = new TextBlock { TextWrapping = TextWrapping.Wrap };
        statusView = new TextBlock { FontSize = 12 };
        panel.Children.Add(messageView);
        panel.Children.Add(statusView);
        var reply = new TextBox { PlaceholderText = "Write a reply…", MaxLength = 150, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64 };
        panel.Children.Add(reply);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var clear = new Button { Content = "Clear" };
        var send = new Button { Content = "Send", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        clear.Click += (_, _) => Safe(() => { message = ""; isNew = false; Update(); Context?.RequestPreviewRefresh(); });
        send.Click += (_, _) => Safe(() => { if (string.IsNullOrWhiteSpace(reply.Text)) return; message = reply.Text; timestamp = DateTime.Now; reply.Text = ""; isNew = false; Update(); Context?.RequestPreviewRefresh(); });
        buttons.Children.Add(clear);
        buttons.Children.Add(send);
        panel.Children.Add(buttons);
        Update();
        return panel;
    }
    public void OnFlyoutShown() => Safe(() => { isNew = false; Update(); Context?.RequestPreviewRefresh(); });
    public void OnFlyoutHidden()
    {
    }
    private void VisibilityChanged(object? sender, bool visible) => Safe(() => preview?.SetActive(visible));
    private void Update(bool arrival = false)
    {
        Log($"state unread={isNew} hasMessage={message.Length > 0} width={PreviewLogicalWidth} arrival={arrival}");
        preview?.SetState(message, isNew, settings.Style, settings.HideTextAfterReading, settings.ScrollStyle, settings.RepeatScroll, arrival);
        sample?.SetState(message, isNew, settings.Style, settings.HideTextAfterReading, settings.ScrollStyle, settings.RepeatScroll, arrival);
        sample?.SetWidth(settings.Style == "Show message" && (isNew || !settings.HideTextAfterReading) && message.Length > 0 ? settings.Width : 56);
        if (messageView != null)
            messageView.Text = message;
        if (statusView != null)
            statusView.Text = message.Length == 0 ? "" : timestamp.ToString("t") + (isNew ? " · New message" : " · Sent");
    }
    public override ValueTask DisposeAsync()
    {
        Safe(() => { if (Context != null) Context.PreviewVisibilityChanged -= VisibilityChanged; preview?.SetActive(false); sample?.SetActive(false); });
        return ValueTask.CompletedTask;
    }
    private sealed class WidgetSettings
    {
        public string Style { get; set; } = "Show message";
        public int Width { get; set; } = 188;
        public string ScrollStyle { get; set; } = "Steady";
        public bool RepeatScroll
        {
            get; set;
        }
        public bool HideTextAfterReading { get; set; } = true;
        public static WidgetSettings FromJson(string? json)
        {
            try
            {
                var s = string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<WidgetSettings>(json) ?? new();
                if (s.Style != "Show message" && s.Style != "Icon only" && s.Style != "None")
                    s.Style = "Show message";
                if (s.ScrollStyle != "Steady" && s.ScrollStyle != "Soft" && s.ScrollStyle != "Loop")
                    s.ScrollStyle = "Steady";
                s.Width = Math.Clamp(s.Width, 120, 320);
                return s;
            }
            catch { return new(); }
        }
        public string ToJson() => JsonSerializer.Serialize(this);
    }
}
