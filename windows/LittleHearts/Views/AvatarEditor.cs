using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed class AvatarEditor : UserControl
{
    private readonly TextBlock emoji;
    private readonly Image icon;
    private FrameworkElement plate = null!;
    public event Action? Clicked;
    public string Avatar
    {
        get => emoji.Text;
        set
        {
            emoji.Text = value ?? "";
            var showEmoji = AvatarEmoji.CanDisplay(value);
            icon.Visibility = showEmoji ? Visibility.Collapsed : Visibility.Visible;
            emoji.Visibility = showEmoji ? Visibility.Visible : Visibility.Collapsed;
            if (plate is Button b)
                b.Background = !showEmoji ? new SolidColorBrush(Microsoft.UI.Colors.Transparent) : (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"];
            if (plate is Border d)
                d.Background = !showEmoji ? new SolidColorBrush(Microsoft.UI.Colors.Transparent) : (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"];
        }
    }

    public AvatarEditor() : this(80, "your") { }

    /// <summary>Names both buttons "Change {value} avatar", for editable editors created in XAML.</summary>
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

    public AvatarEditor(double size, string target = "your", bool isEditable = true)
    {
        emoji = new TextBlock { FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = size * .52, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        icon = new Image { Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri("ms-appx:///windows-256.png")), Width = size, Height = size };
        var face = new Grid();
        face.Children.Add(icon);
        face.Children.Add(emoji);
        var pencilSize = Math.Clamp(size * .32, 22, 30);
        var root = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center };
        UIElement circle;
        if (isEditable)
        {
            var button = new Button
            {
                Width = size,
                Height = size,
                Padding = new Thickness(0),
                Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
                BorderThickness = new Thickness(0),
                Content = face
            };
            button.CornerRadius = new CornerRadius(size / 2);
            DebugTrace.Watch(button, "avatar");
            button.Click += (_, _) => Clicked?.Invoke();
            ToolTipService.SetToolTip(button, $"Change {target} avatar");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, $"Change {target} avatar");
            circle = button;

            var pencil = new Button
            {
                Width = pencilSize,
                Height = pencilSize,
                Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -4, -4),
                Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
                BorderThickness = new Thickness(1),
                Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Edit, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 16 }
            };
            pencil.CornerRadius = new CornerRadius(pencilSize / 2);
            DebugTrace.Watch(pencil, "pencil");
            pencil.Click += (_, _) => Clicked?.Invoke();
            ToolTipService.SetToolTip(pencil, $"Change {target} avatar");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(pencil, $"Change {target} avatar");
            root.Children.Add(pencil);
        }
        else
        {
            circle = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(size / 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
                Child = face
            };
        }

        plate = (FrameworkElement)circle;
        Avatar = "";
        root.Children.Insert(0, circle);
        Content = root;
    }
}
