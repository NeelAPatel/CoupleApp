using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace HeightSpike;
public sealed class Controls : Window
{
    public Controls(Panel panel, int initialMode = 1)
    {
        Title = "Height spike controls";
        var stack = new StackPanel { Padding = new Thickness(20), Spacing = 8 };
        var description = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 390 };
        string[] labels = { "Today", "One timed snap", "Animated panel", "Animated real window" };
        string[] notes =
        {
            "Queue a post-layout fit and anchor it to the primary taskbar work area.",
            "Measure first; grow before navigation, then shrink after Loaded plus the controlled transition duration.",
            "Transparent fixed-height host; acrylic panel and click region animate together. Deactivation hides it.",
            "Fix page layout at its destination height, then resize the real window on each rendered frame."
        };
        for (int i = 0; i < labels.Length; i++)
        {
            int mode = i + 1;
            var button = new RadioButton { Content = labels[i], GroupName = "Mode", IsChecked = mode == initialMode };
            button.Checked += (_, _) => { panel.SetMode(mode); description.Text = notes[mode - 1]; };
            stack.Children.Add(button);
        }
        var slow = new CheckBox { Content = "Slow motion (4× controlled durations)" };
        slow.Checked += (_, _) => panel.Slow = true; slow.Unchecked += (_, _) => panel.Slow = false;
        var show = new Button { Content = "Show panel again" };
        show.Click += (_, _) => panel.SetMode(stack.Children.OfType<RadioButton>().ToList().FindIndex(b => b.IsChecked == true) + 1);
        stack.Children.Add(show); stack.Children.Add(slow); stack.Children.Add(description); description.Text = notes[initialMode - 1];
        Content = stack;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(480, 420));
    }
}
