using System.Text.Json;
using CommunityToolkit.WinUI.Controls;
using FluentIcons.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WidBar.SDK;

namespace WidBarWidget1.ExtensionApp;

public sealed class MainPlugin : WidgetPluginBase, IConfigurableWidgetPlugin, IWidgetFlyoutLifecycle
{
    private const string Avatar = "🐻";
    private WidgetSettings settings = new();
    private WidgetPreview? preview, sample;
    private TextBlock? messageView, statusView;
    private bool isNew = true;
    private int count;
    private string message = "Thinking of you ♥";
    private DateTime timestamp = DateTime.Now;
    public override string Id => "com.littlehearts.widget";
    public override string Name => "Little Hearts";
    public override int PreviewLogicalWidth => settings.Style == "Show message" && (isNew || !settings.HideTextAfterReading) && message.Length > 0 ? settings.Width : 56;
    public override int FlyoutWidth => 360;
    public override int FlyoutHeight => 340;
    private static void Safe(Action action) { try { action(); } catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); } }
    public override async Task InitializeAsync(IWidgetContext context) { settings = WidgetSettings.FromJson(context.SettingsJson); await base.InitializeAsync(context); context.PreviewVisibilityChanged += VisibilityChanged; }
    public override UIElement CreatePreviewContent() { preview = new WidgetPreview(Avatar); Update(); return preview; }
    public UIElement CreateSettingsContent(IWidgetSettingsContext context)
    {
        var draft = WidgetSettings.FromJson(context.SettingsJson);
        var panel = new StackPanel { Spacing = 12, Padding = new Thickness(8) };
        sample = new WidgetPreview(Avatar) { Width = draft.Width, Height = 40, HorizontalAlignment = HorizontalAlignment.Left };
        var size = new TextBlock { FontSize = 12, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] };
        panel.Children.Add(new SettingsCard { Header = "Live preview", IsClickEnabled = false, Content = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = "A sample of your taskbar widget" }, size, new Border { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], Padding = new Thickness(12), Child = sample } } } });
        panel.Children.Add(new TextBlock { Text = "Taskbar", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var styles = new ComboBox { MinWidth = 180 }; styles.Items.Add("Show message"); styles.Items.Add("Icon only"); styles.Items.Add("None"); styles.SelectedItem = draft.Style;
        var slider = new Slider { Minimum = 120, Maximum = 320, StepFrequency = 4, Value = draft.Width, Width = 140 };
        var hide = new ToggleSwitch { IsOn = draft.HideTextAfterReading };
        var number = new NumberBox { Minimum = 120, Maximum = 320, Value = draft.Width, Width = 88, SmallChange = 4, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        var width = new SettingsCard { Header = "Width", Description = "Set the widget width in pixels.", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Resize, FontSize = 20 }, Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { slider, number } } };
        var test = new Button { Content = "Test new message" };
        void Save() => Safe(() => { draft.Style = styles.SelectedItem?.ToString() ?? "Show message"; draft.Width = (int)Math.Round(slider.Value / 4) * 4; number.Value = draft.Width; draft.HideTextAfterReading = hide.IsOn; width.IsEnabled = draft.Style == "Show message"; width.Opacity = width.IsEnabled ? 1 : 0.5; sample.Width = draft.Style == "Show message" && (isNew || !draft.HideTextAfterReading) && message.Length > 0 ? draft.Width : 56; size.Text = $"{sample.Width} px wide"; sample.SetState(message, isNew, draft.Style, draft.HideTextAfterReading); context.SaveSettings(draft.ToJson()); context.RequestPreviewRefresh(); });
        styles.SelectionChanged += (_, _) => Save(); slider.ValueChanged += (_, _) => { if (Math.Abs(number.Value - slider.Value) > .1) number.Value = slider.Value; Save(); }; number.ValueChanged += (_, _) => { if (Math.Abs(slider.Value - number.Value) > .1) slider.Value = number.Value; Save(); }; hide.Toggled += (_, _) => Save();
        test.Click += (_, _) => Safe(() => { count++; message = count % 2 == 1 ? "Can’t wait to make more little memories together with you ♥" : "See you soon ♥"; timestamp = DateTime.Now; isNew = true; Update(true); context.RequestPreviewRefresh(); });
        panel.Children.Add(new SettingsCard { Header = "Viewing tier", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Grid, FontSize = 20 }, Content = styles }); panel.Children.Add(width);
        panel.Children.Add(new SettingsCard { Header = "Hide text after reading", Content = hide }); panel.Children.Add(new SettingsCard { Header = "Test new message", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Mail, FontSize = 20 }, Content = test }); Save(); return panel;
    }
    public override void OnSettingsDraftChanged(string json) => Safe(() => { settings = WidgetSettings.FromJson(json); Update(); Context?.RequestPreviewRefresh(); });
    public override UIElement CreateFlyoutContent()
    {
        var panel = new StackPanel { Padding = new Thickness(24), Spacing = 12 }; panel.Children.Add(new TextBlock { Text = Avatar + "  Partner", FontSize = 20 });
        messageView = new TextBlock { TextWrapping = TextWrapping.Wrap }; statusView = new TextBlock { FontSize = 12 }; panel.Children.Add(messageView); panel.Children.Add(statusView);
        var reply = new TextBox { PlaceholderText = "Write a reply…", MaxLength = 150, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64 }; panel.Children.Add(reply);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right }; var clear = new Button { Content = "Clear" }; var send = new Button { Content = "Send", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        clear.Click += (_, _) => Safe(() => { message = ""; isNew = false; Update(); Context?.RequestPreviewRefresh(); });
        send.Click += (_, _) => Safe(() => { if (string.IsNullOrWhiteSpace(reply.Text)) return; message = reply.Text; timestamp = DateTime.Now; reply.Text = ""; isNew = false; Update(); Context?.RequestPreviewRefresh(); });
        buttons.Children.Add(clear); buttons.Children.Add(send); panel.Children.Add(buttons); Update(); return panel;
    }
    public void OnFlyoutShown() => Safe(() => { isNew = false; Update(); Context?.RequestPreviewRefresh(); });
    public void OnFlyoutHidden() { }
    private void VisibilityChanged(object? sender, bool visible) => Safe(() => preview?.SetActive(visible));
    private void Update(bool arrival = false) { preview?.SetState(message, isNew, settings.Style, settings.HideTextAfterReading, arrival); sample?.SetState(message, isNew, settings.Style, settings.HideTextAfterReading, arrival); sample?.SetWidth(settings.Style == "Show message" && (isNew || !settings.HideTextAfterReading) && message.Length > 0 ? settings.Width : 56); if (messageView != null) messageView.Text = message; if (statusView != null) statusView.Text = message.Length == 0 ? "" : timestamp.ToString("t") + (isNew ? " · New message" : " · Sent"); }
    public override ValueTask DisposeAsync() { Safe(() => { if (Context != null) Context.PreviewVisibilityChanged -= VisibilityChanged; preview?.SetActive(false); sample?.SetActive(false); }); return ValueTask.CompletedTask; }
    private sealed class WidgetSettings
    {
        public string Style { get; set; } = "Show message";
        public int Width { get; set; } = 188;
        public bool HideTextAfterReading { get; set; } = true;
        public static WidgetSettings FromJson(string? json) { try { var s = string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<WidgetSettings>(json) ?? new(); if (s.Style != "Show message" && s.Style != "Icon only" && s.Style != "None") s.Style = "Show message"; s.Width = Math.Clamp(s.Width, 120, 320); return s; } catch { return new(); } }
        public string ToJson() => JsonSerializer.Serialize(this);
    }
}
