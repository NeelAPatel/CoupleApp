using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
namespace HeightSpike;
public abstract class SpikePage : Page
{
    public Grid Body { get; } = new() { Padding = new Thickness(20) };
    protected StackPanel Stack = new() { Spacing = 12 };
    protected SpikePage() { Body.Children.Add(Stack); Content = new ScrollViewer { Content = Body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; }
    protected void Heading(string text) => Stack.Children.Add(new TextBlock { Text = text, FontSize = 24 });
    protected void Text(string text) => Stack.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
    protected void Link(string text, Type page, bool drill = true)
    {
        var button = new Button { Content = text }; button.Click += (_, _) => Panel.Instance?.Navigate(page, drill); Stack.Children.Add(button);
    }
}
public sealed partial class MainPage : SpikePage
{
    public MainPage() { InitializeComponent(); Heading("Little Hearts"); Text("Send a little note to someone you love."); Stack.Children.Add(new TextBox { PlaceholderText = "Write a message" }); Link("Settings", typeof(SettingsPage)); Link("Pick avatar", typeof(AvatarPage), false); }
}
public sealed partial class SettingsPage : SpikePage
{
    public Expander AboutSection { get; }

    public SettingsPage()
    {
        InitializeComponent();
        Heading("Settings"); Text("Make Little Hearts feel like yours.");
        foreach (var name in new[] { "Launch at sign in", "Show in taskbar", "Show notifications", "Play sounds" }) Stack.Children.Add(new ToggleSwitch { Header = name });
        Stack.Children.Add(new ComboBox { Header = "Appearance", ItemsSource = new[] { "System", "Light", "Dark" }, SelectedIndex = 0 });
        Link("Pick avatar", typeof(AvatarPage));
        AboutSection = new Expander { Header = "About", Content = new TextBlock { Text = "Little Hearts connects you with someone special.\nVersion 1.0\nMade with care.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) } };
        Stack.Children.Add(AboutSection);
    }
}
public sealed partial class AvatarPage : SpikePage
{
    public AvatarPage()
    {
        InitializeComponent();
        Heading("Pick avatar"); Text("Choose an avatar for your profile.");
        var search = new TextBox { PlaceholderText = "Search avatars" }; Stack.Children.Add(search);
        var results = new WrapPanelReplacement(); Stack.Children.Add(results);
        void Update() { results.Update(search.Text); Panel.Instance?.ContentChanged(); }
        search.TextChanged += (_, _) => Update(); results.Update("");
    }
}
public sealed class WrapPanelReplacement : StackPanel
{
    public void Update(string query)
    {
        Children.Clear();
        var names = new[] { "Cat", "Dog", "Fox", "Bear", "Panda", "Rabbit", "Owl", "Heart" }.Where(x => x.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        for (int i = 0; i < names.Length; i += 2) { var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; foreach (var name in names.Skip(i).Take(2)) row.Children.Add(new Button { Content = name, Width = 140 }); Children.Add(row); }
        if (names.Length == 0) Children.Add(new TextBlock { Text = "No avatars found." });
    }
}

