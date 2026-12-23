using System.Text.Json;
using FluentIcons.Common;
using FluentIcons.WinUI;
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using WidBar.SDK;
using Windows.UI.ViewManagement;

namespace WidBarWidget1.ExtensionApp;

public sealed class MainPlugin : WidgetPluginBase, IConfigurableWidgetPlugin, IWidgetFlyoutLifecycle
{
    private const string ShowMessage = "Show message";
    private const string NewMessageIcon = "New message icon";
    private const string HeartOnly = "Heart only";
    private readonly UISettings uiSettings = new();
    private WidgetSettings settings = new();
    private TextBlock? messageText;
    private TextBlock? messageView;
    private TextBlock? statusView;
    private FluentIcon? envelope;
    private InfoBadge? heart;
    private Storyboard? pulse;
    private FrameworkElement? preview;
    private bool isNew = true;
    private string message = "Thinking of you ♥";
    private DateTime timestamp = DateTime.Now;

    public override string Id => "com.littlehearts.widget";
    public override string Name => "Little Hearts";
    public override int PreviewLogicalWidth => settings.Style == ShowMessage ? settings.Width : settings.Style == NewMessageIcon && isNew ? 80 : 56;
    public override int FlyoutWidth => 360;
    public override int FlyoutHeight => 340;

    public override async Task InitializeAsync(IWidgetContext context)
    {
        settings = WidgetSettings.FromJson(context.SettingsJson);
        await base.InitializeAsync(context);
        context.PreviewVisibilityChanged += PreviewVisibilityChanged;
    }

    public override UIElement CreatePreviewContent()
    {
        var row = new Grid { Padding = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        var content = new Grid { VerticalAlignment = VerticalAlignment.Center };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var avatar = new Grid { Width = 32, Height = 32 };
        avatar.Children.Add(new TextBlock { Text = "🐻", FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        heart = new InfoBadge
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -3, -5, 0),
            IconSource = new FluentIconSource { Icon = FluentIcons.Common.Icon.Heart, IconVariant = IconVariant.Filled, FontSize = 9 }
        };
        avatar.Children.Add(heart);
        content.Children.Add(avatar);
        envelope = new FluentIcon { Icon = FluentIcons.Common.Icon.Mail, IconVariant = IconVariant.Filled, FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        Grid.SetColumn(envelope, 1);
        content.Children.Add(envelope);
        messageText = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, Margin = new Thickness(8, 0, 0, 0) };
        Grid.SetColumn(messageText, 2);
        content.Children.Add(messageText);
        row.Children.Add(content);
        preview = row;
        row.Loaded += (_, _) => Update();
        Update();
        return row;
    }

    public UIElement CreateSettingsContent(IWidgetSettingsContext context)
    {
        var draft = WidgetSettings.FromJson(context.SettingsJson);
        var panel = new StackPanel { Spacing = 12, Padding = new Thickness(8) };
        var sample = new TextBlock { FontSize = 13 };
        var size = new TextBlock { FontSize = 12, Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] };
        panel.Children.Add(new SettingsCard { Header = "Live preview", IsClickEnabled = false, Content = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = "A sample of your taskbar widget" }, size, new Border { Background = (Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], Padding = new Thickness(12), Child = sample } } } });
        panel.Children.Add(new TextBlock { Text = "Taskbar", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var styles = new ComboBox { MinWidth = 180, SelectedItem = draft.Style };
        styles.Items.Add(ShowMessage); styles.Items.Add(NewMessageIcon); styles.Items.Add(HeartOnly);
        var slider = new Slider { Minimum = 120, Maximum = 320, StepFrequency = 4, Value = draft.Width, Width = 140 };
        var number = new NumberBox { Minimum = 120, Maximum = 320, Value = draft.Width, Width = 88, SmallChange = 4, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        var width = new SettingsCard { Header = "Width", Description = "Set the widget width in pixels.", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Resize, FontSize = 20 }, Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { slider, number } } };
        var test = new Button { Content = "Test new message" };
        void Save() { if (styles.SelectedItem is not null) draft.Style = styles.SelectedItem.ToString()!; draft.Width = (int)Math.Round(slider.Value / 4) * 4; number.Value = draft.Width; width.IsEnabled = draft.Style == ShowMessage; width.Opacity = width.IsEnabled ? 1 : 0.5; var w = draft.Style == ShowMessage ? draft.Width : draft.Style == NewMessageIcon ? 80 : 56; size.Text = $"{w} px wide"; sample.Text = draft.Style == ShowMessage ? "🐻  ♥  Thinking of you ♥" : draft.Style == NewMessageIcon ? "🐻  ✉" : "🐻  ♥"; context.SaveSettings(draft.ToJson()); context.RequestPreviewRefresh(); }
        styles.SelectionChanged += (_, _) => Save();
        slider.ValueChanged += (_, _) => { if (Math.Abs(number.Value - slider.Value) > .1) number.Value = slider.Value; Save(); };
        number.ValueChanged += (_, _) => { if (Math.Abs(slider.Value - number.Value) > .1) slider.Value = number.Value; Save(); };
        test.Click += (_, _) => { isNew = true; Update(); Save(); };
        panel.Children.Add(new SettingsCard { Header = "Taskbar style", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Grid, FontSize = 20 }, Content = styles }); panel.Children.Add(width);
        panel.Children.Add(new SettingsCard { Header = "Test new message", HeaderIcon = new FluentIcon { Icon = FluentIcons.Common.Icon.Mail, FontSize = 20 }, Content = test }); Save(); return panel;
    }
    public override void OnSettingsDraftChanged(string settingsJson)
    {
        settings = WidgetSettings.FromJson(settingsJson);
        Update();
        Context?.RequestPreviewRefresh();
    }

    public override UIElement CreateFlyoutContent()
    {
        var panel = new StackPanel { Padding = new Thickness(24), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = "🐻  Partner", FontSize = 20 });
        messageView = new TextBlock { TextWrapping = TextWrapping.Wrap };
        statusView = new TextBlock { FontSize = 12 };
        panel.Children.Add(messageView);
        panel.Children.Add(statusView);
        var reply = new TextBox { PlaceholderText = "Write a reply…", MaxLength = 150, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64 };
        panel.Children.Add(reply);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var clear = new Button { Content = "Clear" };
        var send = new Button { Content = "Send", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        clear.Click += (_, _) => { message = ""; isNew = false; Update(); Context?.RequestPreviewRefresh(); };
        send.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(reply.Text)) return;
            message = reply.Text;
            timestamp = DateTime.Now;
            reply.Text = "";
            isNew = false;
            Update();
            Context?.RequestPreviewRefresh();
        };
        buttons.Children.Add(clear); buttons.Children.Add(send); panel.Children.Add(buttons);
        Update();
        return panel;
    }

    public void OnFlyoutShown()
    {
        isNew = false;
        Update();
        Context?.RequestPreviewRefresh();
    }

    public void OnFlyoutHidden() { }

    private void PreviewVisibilityChanged(object? sender, bool visible)
    {
        if (visible) Update(); else StopPulse();
    }

    private void Update()
    {
        var showMessage = settings.Style == ShowMessage;
        var showEnvelope = settings.Style == NewMessageIcon && isNew;
        if (heart is not null) heart.Visibility = isNew ? Visibility.Visible : Visibility.Collapsed;
        if (isNew && settings.Style != HeartOnly && (Context?.IsPreviewVisible ?? true) && uiSettings.AnimationsEnabled) StartPulse(); else StopPulse();
        if (envelope is not null) envelope.Visibility = showEnvelope ? Visibility.Visible : Visibility.Collapsed;
        if (messageText is not null) { messageText.Text = message; messageText.Visibility = showMessage ? Visibility.Visible : Visibility.Collapsed; }
        if (messageView is not null) messageView.Text = message;
        if (statusView is not null) statusView.Text = message.Length == 0 ? "" : timestamp.ToString("t") + (isNew ? " · New message" : " · Sent");
    }

    private void StartPulse()
    {
        if (heart is null || pulse is not null) return;
        var scale = new ScaleTransform { ScaleX = 1, ScaleY = 1 };
        heart.RenderTransform = scale;
        heart.RenderTransformOrigin = new Windows.Foundation.Point(.5, .5);
        pulse = new Storyboard { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true };
        var animation = new DoubleAnimation { From = 1, To = 1.18, Duration = new Duration(TimeSpan.FromMilliseconds(650)), EnableDependentAnimation = true };
        Storyboard.SetTarget(animation, heart); Storyboard.SetTargetProperty(animation, "(UIElement.RenderTransform).(ScaleTransform.ScaleX)"); pulse.Children.Add(animation);
        var y = new DoubleAnimation { From = 1, To = 1.18, Duration = new Duration(TimeSpan.FromMilliseconds(650)), EnableDependentAnimation = true }; Storyboard.SetTarget(y, heart); Storyboard.SetTargetProperty(y, "(UIElement.RenderTransform).(ScaleTransform.ScaleY)"); pulse.Children.Add(y);
        pulse.Begin();
    }

    private void StopPulse()
    {
        pulse?.Stop(); pulse = null;
        if (heart is not null) heart.RenderTransform = null;
    }

    public override ValueTask DisposeAsync()
    {
        if (Context is not null) Context.PreviewVisibilityChanged -= PreviewVisibilityChanged;
        StopPulse();
        return ValueTask.CompletedTask;
    }

    private sealed class WidgetSettings
    {
        public string Style { get; set; } = NewMessageIcon;
        public int Width { get; set; } = 188;
        public static WidgetSettings FromJson(string? json)
        {
            try { return string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<WidgetSettings>(json) ?? new(); }
            catch (JsonException) { return new(); }
        }
        public string ToJson() => JsonSerializer.Serialize(this);
    }
}


