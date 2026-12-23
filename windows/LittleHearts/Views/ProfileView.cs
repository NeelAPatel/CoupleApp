using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CommunityToolkit.WinUI.Controls;

namespace LittleHearts.Views;

public sealed class ProfileView : UserControl
{
    private readonly CoupleClient client;
    private readonly Grid root = new();
    private readonly StackPanel profilePage = new() { Spacing = 12 };
    private readonly StackPanel pickerPage = new() { Spacing = 12 };
    private readonly TextBox name = new() { Header = "Partner name", PlaceholderText = "Partner", MaxLength = 24 };
    private FrameworkElement? activePage;
    private string avatar = "🐻";
    private bool editing;
    private bool directPicker;
    private readonly List<string> recent = new() { "🐻", "🐱" };
    private static readonly Dictionary<string, string[]> Groups = new()
    {
        ["Animals"] = new[] { "🐻", "🐱", "🐰", "🐼", "🦊", "🐸", "🐝", "🐶" },
        ["Nature"] = new[] { "🌷", "🌻", "🌙", "⭐", "🌈", "🍀" },
        ["Faces"] = new[] { "😊", "🥰", "😎", "😍", "🤗", "😺" },
        ["Hearts"] = new[] { "❤️", "💖", "💜", "💛", "💚", "🩷" }
    };

    public event Action? Finished;
    public event Action<FrameworkElement, FrameworkElement, bool>? TransitionRequested;

    public ProfileView(CoupleClient client)
    {
        this.client = client;
        root.Children.Add(profilePage);
        root.Children.Add(pickerPage);
        pickerPage.Visibility = Visibility.Collapsed;
        Content = root;
    }

    public void Start(bool edit, bool picker = false)
    {
        editing = edit;
        directPicker = picker;
        avatar = client.Settings.Avatar;
        name.Text = client.Profile.Name == "Partner" ? "" : client.Profile.Name;
        BuildProfilePage();
        if (picker) BuildPickerPage();
        ShowImmediately(picker ? pickerPage : profilePage);
    }

    private static Button Back(Action action)
    {
        var button = new Button { Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.ArrowLeft, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 20 } };
        ToolTipService.SetToolTip(button, "Back");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, "Back");
        button.Click += (_, _) => action();
        return button;
    }

    private void BuildProfilePage()
    {
        profilePage.Children.Clear();
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        if (editing) heading.Children.Add(Back(() => Finished?.Invoke()));
        heading.Children.Add(new TextBlock
        {
            Text = editing ? "Edit partner" : "Name your partner",
            FontSize = 20,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        profilePage.Children.Add(heading);

        if (!editing)
        {
            var avatarRow = new Grid { MinHeight = 40 };
            avatarRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avatarRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            avatarRow.Children.Add(new TextBlock { Text = "Your avatar", VerticalAlignment = VerticalAlignment.Center });
            var chooseAvatar = new Button { Content = avatar + " Change" };
            ToolTipService.SetToolTip(chooseAvatar, "Choose your avatar");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(chooseAvatar, "Your avatar");
            Motion.Interactive(chooseAvatar, 1.03);
            chooseAvatar.Click += (_, _) => ShowPicker();
            Grid.SetColumn(chooseAvatar, 1);
            avatarRow.Children.Add(chooseAvatar);
            profilePage.Children.Add(avatarRow);
        }

        profilePage.Children.Add(name);
        profilePage.Children.Add(new TextBlock { Text = "Saved on this computer only." });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = editing ? "Cancel" : "Skip" };
        cancel.Click += async (_, _) => { if (editing) Finished?.Invoke(); else await Save(); };
        actions.Children.Add(cancel);
        var save = (Button)Microsoft.UI.Xaml.Markup.XamlReader.Load("<Button xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Style='{StaticResource AccentButtonStyle}' />");
        save.Content = editing ? "Save" : "Continue";
        save.Click += async (_, _) => await Save();
        actions.Children.Add(save);
        profilePage.Children.Add(actions);
    }

    private async Task Save()
    {
        try
        {
            if (directPicker)
            {
                await client.SetSettingsAsync(client.Settings with { Avatar = avatar });
            }
            else
            {
                if (!editing) await client.SetSettingsAsync(client.Settings with { Avatar = avatar });
                await client.SetProfileAsync(new PartnerProfile(string.IsNullOrWhiteSpace(name.Text) ? "Partner" : name.Text.Trim()));
            }
            Finished?.Invoke();
        }
        catch
        {
            profilePage.Children.Add(new TextBlock { Text = "Could not save. Please try again." });
        }
    }

    private void ShowPicker()
    {
        BuildPickerPage();
        SwitchPage(pickerPage, true);
    }

    private void BuildPickerPage()
    {
        pickerPage.Children.Clear();
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        heading.Children.Add(Back(() => { if (directPicker) Finished?.Invoke(); else SwitchPage(profilePage, false); }));
        heading.Children.Add(new TextBlock { Text = "Choose avatar", FontSize = 20, VerticalAlignment = VerticalAlignment.Center });
        pickerPage.Children.Add(heading);
        var search = new TextBox { PlaceholderText = "Search emoji" };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(search, "Search emoji");
        pickerPage.Children.Add(search);
        var categories = new Segmented { HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var category in new[] { "All", "Animals", "Nature", "Faces", "Hearts" })
        {
            var item = new SegmentedItem { Content = category, Padding = new Thickness(4, 6, 4, 6), MinWidth = 0 };
            Motion.Interactive(item);
            categories.Items.Add(item);
        }
        pickerPage.Children.Add(categories);
        var results = new StackPanel { Spacing = 8 };
        pickerPage.Children.Add(results);

        void Render()
        {
            results.Children.Clear();
            var query = search.Text.Trim();
            var category = (categories.SelectedItem as SegmentedItem)?.Content?.ToString() ?? "All";
            void AddGrid(string title, IEnumerable<string> values)
            {
                var items = values.ToArray();
                results.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                var grid = new GridView { IsItemClickEnabled = true, SelectionMode = ListViewSelectionMode.None, MaxHeight = 230, ItemsSource = items };
                grid.ItemClick += async (_, args) =>
                {
                    avatar = (string)args.ClickedItem;
                    recent.Remove(avatar);
                    recent.Insert(0, avatar);
                    if (recent.Count > 8) recent.RemoveAt(8);
                    if (directPicker) await Save();
                    else
                    {
                        BuildProfilePage();
                        SwitchPage(profilePage, false);
                    }
                };
                results.Children.Add(grid);
            }

            if (query.Length == 0) AddGrid("Recent", recent);
            var matches = Groups.Where(group => category == "All" || group.Key == category)
                .SelectMany(group => group.Value.Where(value => (group.Key + " " + value).Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            if (matches.Length == 0) results.Children.Add(new TextBlock { Text = "No matching emoji." });
            else AddGrid("Emoji", matches);
        }

        search.TextChanged += (_, _) => Render();
        categories.SelectionChanged += (_, _) => Render();
        categories.SelectedIndex = 0;
        Render();
    }

    private void ShowImmediately(FrameworkElement page)
    {
        activePage = page;
        profilePage.Visibility = page == profilePage ? Visibility.Visible : Visibility.Collapsed;
        pickerPage.Visibility = page == pickerPage ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SwitchPage(FrameworkElement page, bool forward)
    {
        if (activePage == page) return;
        var previous = activePage;
        activePage = page;
        if (previous is null)
        {
            ShowImmediately(page);
            return;
        }
        if (TransitionRequested is { } transition) transition(previous, page, forward);
        else
        {
            previous.Visibility = Visibility.Collapsed;
            page.Visibility = Visibility.Visible;
        }
    }
}
