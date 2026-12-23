using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using CommunityToolkit.WinUI.Controls;

namespace LittleHearts.Views;

public sealed class ProfileView : UserControl
{
    private readonly CoupleClient client;
    private readonly StackPanel root = new() { Spacing = 12 };
    private readonly TextBox name = new() { Header = "Partner name", PlaceholderText = "Partner", MaxLength = 24 };
    private string avatar = "🐻";
    private bool editing, directPicker;
    private readonly List<string> recent = new() { "🐻", "🐱" };
    private static readonly Dictionary<string, string[]> Groups = new() {
        ["Animals"] = new[] { "🐻", "🐱", "🐰", "🐼", "🦊", "🐸", "🐝", "🐶" },
        ["Nature"] = new[] { "🌷", "🌻", "🌙", "⭐", "🌈", "🍀" },
        ["Faces"] = new[] { "😊", "🥰", "😎", "😍", "🤗", "😺" },
        ["Hearts"] = new[] { "❤️", "💖", "💜", "💛", "💚", "🩷" }
    };
    public event Action? Finished;
    public ProfileView(CoupleClient client) { this.client = client; Content = root; }
    public void Start(bool edit, bool picker = false)
    {
        editing = edit; directPicker = picker; avatar = client.Profile.Avatar;
        name.Text = client.Profile.Name == "Partner" ? "" : client.Profile.Name;
        if (picker) ShowPicker(); else ShowProfile();
    }
    private static Button Back(Action action)
    {
        var b = new Button { Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.ArrowLeft, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 20 } };
        ToolTipService.SetToolTip(b, "Back"); Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(b, "Back");
        b.Click += (_, _) => action(); return b;
    }
    private void ShowProfile()
    {
        root.Children.Clear();
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        if (editing) heading.Children.Add(Back(() => Finished?.Invoke()));
        heading.Children.Add(new TextBlock { Text = editing ? "Edit partner" : "Name your partner", FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(heading);
        var row = new Grid { Height = 90 };
        var circle = new Border { Width = 80, Height = 80, CornerRadius = new CornerRadius(40), HorizontalAlignment = HorizontalAlignment.Center, Child = new TextBlock { Text = avatar, FontSize = 42, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        row.Children.Add(circle);
        var pencil = new Button { Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Edit, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 20 }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(130, 0, 0, 0), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        ToolTipService.SetToolTip(pencil, "Choose avatar"); Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(pencil, "Choose avatar"); pencil.Click += (_, _) => ShowPicker(); row.Children.Add(pencil); root.Children.Add(row);
        root.Children.Add(name); root.Children.Add(new TextBlock { Text = "Saved on this computer only." });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = editing ? "Cancel" : "Skip" }; cancel.Click += async (_, _) => { if (editing) Finished?.Invoke(); else await Save(); }; actions.Children.Add(cancel);
        var save = (Button)Microsoft.UI.Xaml.Markup.XamlReader.Load("<Button xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Style='{StaticResource AccentButtonStyle}' />"); save.Content = editing ? "Save" : "Continue"; save.Click += async (_, _) => await Save(); actions.Children.Add(save); root.Children.Add(actions);
    }
    private async Task Save()
    {
        try { await client.SetProfileAsync(new PartnerProfile(string.IsNullOrWhiteSpace(name.Text) ? "Partner" : name.Text.Trim(), avatar)); Finished?.Invoke(); }
        catch { root.Children.Add(new TextBlock { Text = "Could not save. Please try again." }); }
    }
    private void ShowPicker()
    {
        root.Children.Clear();
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 }; heading.Children.Add(Back(() => { if (directPicker) Finished?.Invoke(); else ShowProfile(); })); heading.Children.Add(new TextBlock { Text = "Choose avatar", FontSize = 20, VerticalAlignment = VerticalAlignment.Center }); root.Children.Add(heading);
        var search = new TextBox { PlaceholderText = "Search emoji" }; Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(search, "Search emoji"); root.Children.Add(search);
        var categories = new Segmented { HorizontalAlignment = HorizontalAlignment.Stretch }; foreach (var category in new[] { "All", "Animals", "Nature", "Faces", "Hearts" }) categories.Items.Add(new SegmentedItem { Content = category, Padding = new Thickness(4, 6, 4, 6), MinWidth = 0 }); root.Children.Add(categories);
        var results = new StackPanel { Spacing = 8 }; root.Children.Add(results);
        void Render()
        {
            results.Children.Clear(); var query = search.Text.Trim(); var category = (categories.SelectedItem as SegmentedItem)?.Content?.ToString() ?? "All";
            void Grid(string title, IEnumerable<string> values)
            {
                var items = values.ToArray(); results.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                var grid = new GridView { IsItemClickEnabled = true, SelectionMode = ListViewSelectionMode.None, MaxHeight = 230, ItemsSource = items };
                grid.ItemClick += async (_, e) => { avatar = (string)e.ClickedItem; recent.Remove(avatar); recent.Insert(0, avatar); if (recent.Count > 8) recent.RemoveAt(8); if (directPicker) await Save(); else ShowProfile(); }; results.Children.Add(grid);
            }
            if (query.Length == 0) Grid("Recent", recent);
            var matches = Groups.Where(g => category == "All" || g.Key == category).SelectMany(g => g.Value.Where(v => (g.Key + " " + v).Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (matches.Length == 0) results.Children.Add(new TextBlock { Text = "No matching emoji." }); else Grid("Emoji", matches);
        }
        search.TextChanged += (_, _) => Render(); categories.SelectionChanged += (_, _) => Render(); categories.SelectedIndex = 0; Render();
    }
}


