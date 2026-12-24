using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace LittleHearts.Views;

public sealed class AvatarFace : UserControl
{
    private readonly TextBlock emoji = new() { HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Segoe UI Emoji") };
    private readonly Image icon = new() { Source = new BitmapImage(new Uri("ms-appx:///windows-256.png")), Stretch = Microsoft.UI.Xaml.Media.Stretch.Uniform };

    public AvatarFace()
    {
        IsHitTestVisible = false;
        var face = new Grid();
        face.Children.Add(icon);
        face.Children.Add(emoji);
        Content = face;
        SizeChanged += (_, _) => { icon.Width = ActualWidth; icon.Height = ActualWidth; emoji.FontSize = FontSize; };
        Avatar = null;
    }

    public string? Avatar
    {
        set
        {
            emoji.Text = value ?? "";
            var showEmoji = AvatarEmoji.CanDisplay(value);
            emoji.Visibility = showEmoji ? Visibility.Visible : Visibility.Collapsed;
            icon.Visibility = showEmoji ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
