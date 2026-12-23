using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed class AvatarEditor : UserControl
{
    private readonly TextBlock emoji;
    public event Action? Clicked;
    public string Avatar { get => emoji.Text; set => emoji.Text = value; }

    public AvatarEditor() : this(80, "your") { }

    /// <summary>Names both buttons "Change {value} avatar", for editors created in XAML.</summary>
    public string Target
    {
        set
        {
            foreach (var button in ((Grid)Content).Children.OfType<Button>())
            {
                ToolTipService.SetToolTip(button, $"Change {value} avatar");
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, $"Change {value} avatar");
            }
        }
    }

    public AvatarEditor(double size, string target = "your")
    {
        emoji = new TextBlock { FontSize = size * .52, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var pencilSize = Math.Clamp(size * .32, 22, 30);
        var root = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center };
        var circle = new Button
        {
            Width = size, Height = size, Padding = new Thickness(0),
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            BorderThickness = new Thickness(0),
            Content = emoji
        };
        circle.CornerRadius = new CornerRadius(size / 2);
        circle.Click += (_, _) => Clicked?.Invoke();
        ToolTipService.SetToolTip(circle, $"Change {target} avatar");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(circle, $"Change {target} avatar");

        var pencil = new Button
        {
            Width = pencilSize, Height = pencilSize, Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, -4, -4),
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            BorderThickness = new Thickness(1),
            Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Edit, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = pencilSize * .55 }
        };
        pencil.CornerRadius = new CornerRadius(pencilSize / 2);
        pencil.Click += (_, _) => Clicked?.Invoke();
        ToolTipService.SetToolTip(pencil, $"Change {target} avatar");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(pencil, $"Change {target} avatar");
        root.Children.Add(circle);
        root.Children.Add(pencil);
        Content = root;
    }
}
