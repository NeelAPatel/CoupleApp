using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace PencilSpike;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(720, 640));
    }

    private void Pencil_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement target) return;

        var flyout = new Flyout();
        var choices = new[] { "🐻", "🦊", "🐱", "🐼", "🐸", "🐰" };
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var emoji in choices)
        {
            var choice = new Button { Content = emoji, FontSize = 24, Padding = new Thickness(6) };
            choice.Click += (_, _) =>
            {
                var avatar = target.Tag?.ToString() == "Sam" ? SamEmoji : YouEmoji;
                avatar.Text = emoji;
                flyout.Hide();
            };
            panel.Children.Add(choice);
        }
        flyout.Content = panel;
        flyout.ShowAt(target);
    }
}
