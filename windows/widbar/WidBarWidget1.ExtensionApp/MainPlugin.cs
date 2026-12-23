using FluentIcons.Common;
using FluentIcons.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WidBar.SDK;

namespace WidBarWidget1.ExtensionApp;

public sealed class MainPlugin : WidgetPluginBase
{
    private TextBlock? messageView, statusView;
    private FluentIcon? envelope;
    private string message = "Thinking of you ♥";
    private bool isNew = true;
    private DateTime timestamp = DateTime.Now;
    public override string Id => "com.littlehearts.widget";
    public override string Name => "Little Hearts";
    public override int PreviewLogicalWidth => 80;
    public override int FlyoutWidth => 360;
    public override int FlyoutHeight => 340;

    public override UIElement CreatePreviewContent()
    {
        envelope = new FluentIcon { Icon = FluentIcons.Common.Icon.Mail, IconVariant = IconVariant.Filled, FontSize = 18, VerticalAlignment = VerticalAlignment.Center };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Text = "🐻", FontSize = 18, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(envelope);
        Update();
        return row;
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
        clear.Click += (_, _) => { message = ""; isNew = false; Update(); };
        send.Click += (_, _) => { if (string.IsNullOrWhiteSpace(reply.Text)) return; message = reply.Text; timestamp = DateTime.Now; reply.Text = ""; isNew = false; Update(); };
        buttons.Children.Add(clear); buttons.Children.Add(send); panel.Children.Add(buttons);
        Update();
        return panel;
    }

    private void Update()
    {
        if (envelope is not null) envelope.IconVariant = isNew ? IconVariant.Filled : IconVariant.Regular;
        if (messageView is not null) messageView.Text = message;
        if (statusView is not null) statusView.Text = message.Length == 0 ? "" : timestamp.ToString("t") + (isNew ? " · New message" : " · Sent");
    }
}


