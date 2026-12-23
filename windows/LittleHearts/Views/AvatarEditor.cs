using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed class AvatarEditor : UserControl
{
    private readonly TextBlock emoji = new() { FontSize = 42, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    public event Action? Clicked;
    public string Avatar { get => emoji.Text; set => emoji.Text = value; }
    public UIElement AnimationElement => emoji;

    public AvatarEditor()
    {
        var root = new Grid { Width = 80, Height = 80, HorizontalAlignment = HorizontalAlignment.Center };
        var circle = new Button
        {
            Width = 80, Height = 80, Padding = new Thickness(0),
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            BorderThickness = new Thickness(0),
            Content = emoji
        };
        circle.CornerRadius = new CornerRadius(40);
        circle.Click += (_, _) => Clicked?.Invoke();
        ToolTipService.SetToolTip(circle, "Change your avatar");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(circle, "Change your avatar");

        var pencil = new Button
        {
            Width = 28, Height = 28, Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, -4, -4),
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            BorderThickness = new Thickness(1),
            Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Edit, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 14 }
        };
        pencil.CornerRadius = new CornerRadius(14);
        pencil.Click += (_, _) => Clicked?.Invoke();
        ToolTipService.SetToolTip(pencil, "Change your avatar");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(pencil, "Change your avatar");
        root.Children.Add(circle);
        root.Children.Add(pencil);
        Content = root;
    }
}
