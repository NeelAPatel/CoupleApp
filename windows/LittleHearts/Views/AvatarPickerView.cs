using System.Text.Json;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed class AvatarPickerView : UserControl
{
    private sealed record EmojiEntry(string Emoji, string Words, string Category);

    private static readonly EmojiEntry[] Catalog = LoadCatalog();
    private static readonly Dictionary<string, EmojiEntry> CatalogByEmoji = Catalog
        .GroupBy(item => item.Emoji, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
    private static readonly DataTemplate EmojiTemplate = (DataTemplate)XamlReader.Load("""
        <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
            <Grid Width="48" Height="48">
                <TextBlock Text="{Binding Emoji}" FontSize="28" HorizontalAlignment="Center" VerticalAlignment="Center" />
            </Grid>
        </DataTemplate>
        """);

    private readonly List<EmojiEntry> recent = [];
    private readonly StackPanel recentButtons = new() { Orientation = Orientation.Horizontal, Spacing = 2 };
    private readonly AutoSuggestBox search;
    private readonly SelectorBar categories;
    private readonly GridView emojiGrid;
    private readonly TextBlock emptyState = new()
    {
        Text = "No matching emoji.",
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private readonly TextBlock currentAvatarText = new() { FontSize = 48, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly DispatcherQueueTimer searchTimer;
    private string currentAvatar;
    private bool rendering;

    public event Action<string>? AvatarSelected;

    private static EmojiEntry[] LoadCatalog()
    {
        using var stream = typeof(AvatarPickerView).Assembly.GetManifestResourceStream("LittleHearts.emoji.json")
            ?? throw new InvalidOperationException("The embedded emoji catalog is missing.");
        using var document = JsonDocument.Parse(stream);
        var entries = new List<EmojiEntry>();
        foreach (var category in document.RootElement.GetProperty("categories").EnumerateArray())
        {
            var categoryName = category.GetProperty("name").GetString() ?? "";
            foreach (var value in category.GetProperty("emoji").EnumerateArray())
            {
                if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() < 2) continue;
                var emoji = value[0].GetString();
                if (string.IsNullOrEmpty(emoji)) continue;
                var words = value[1].GetString() ?? "";
                entries.Add(new EmojiEntry(emoji, words, categoryName));
            }
        }

        return entries.ToArray();
    }

    public void SetCurrentAvatar(string avatar)
    {
        currentAvatar = avatar;
        currentAvatarText.Text = avatar;
        AddRecent(avatar);
        UpdateRecentButtons();
        SelectCurrentEmoji();
    }

    public AvatarPickerView(string currentAvatar, bool showHeader = true)
    {
        this.currentAvatar = currentAvatar;
        AddRecent(currentAvatar);

        var root = new Grid { RowSpacing = 8, VerticalAlignment = VerticalAlignment.Stretch };
        var row = 0;
        if (showHeader)
        {
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 0, 0, 4) };
            header.Children.Add(new Border
            {
                Width = 84,
                Height = 84,
                CornerRadius = new CornerRadius(42),
                Background = (Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"],
                Child = currentAvatarText
            });
            header.Children.Add(new TextBlock { Text = "Choose avatar", FontSize = 20, VerticalAlignment = VerticalAlignment.Center });
            root.Children.Add(header);
            Grid.SetRow(header, row++);
        }

        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var sectionHeader = new TextBlock
        {
            Text = "Avatar emoji",
            Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"],
            Margin = new Thickness(2, 4, 0, 0)
        };
        root.Children.Add(sectionHeader);
        Grid.SetRow(sectionHeader, row++);

        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        search = new AutoSuggestBox
        {
            PlaceholderText = "Search emoji",
            QueryIcon = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Search, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 16 }
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(search, "Search emoji");
        root.Children.Add(search);
        Grid.SetRow(search, row++);

        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        categories = new SelectorBar();
        foreach (var category in new[] { "All", "Smileys", "Nature", "Food", "Activities", "Travel", "Symbols" })
            categories.Items.Add(new SelectorBarItem { Text = category });
        categories.SelectedItem = categories.Items[0];
        var categoryScroller = new ScrollViewer
        {
            Content = categories,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Disabled
        };
        root.Children.Add(categoryScroller);
        Grid.SetRow(categoryScroller, row++);

        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var recentRow = new Grid { ColumnSpacing = 10, MinHeight = 48 };
        recentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        recentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        recentRow.Children.Add(new TextBlock
        {
            Text = "Recent",
            Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"],
            VerticalAlignment = VerticalAlignment.Center
        });
        var recentScroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Auto,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = recentButtons
        };
        Grid.SetColumn(recentScroller, 1);
        recentRow.Children.Add(recentScroller);
        root.Children.Add(recentRow);
        Grid.SetRow(recentRow, row++);

        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        emojiGrid = new GridView
        {
            SelectionMode = ListViewSelectionMode.Single,
            IsItemClickEnabled = false,
            ItemsSource = Array.Empty<EmojiEntry>(),
            ItemTemplate = EmojiTemplate,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(0)
        };
        // The panel page sizes itself to its content, so the grid needs its own height there to stay virtualized.
        if (showHeader) emojiGrid.Height = 264;
        emojiGrid.ContainerContentChanging += (_, args) =>
        {
            if (args.ItemContainer is GridViewItem item)
            {
                item.Width = 48;
                item.Height = 48;
                item.Padding = new Thickness(0);
                item.HorizontalContentAlignment = HorizontalAlignment.Center;
                item.VerticalContentAlignment = VerticalAlignment.Center;
            }
        };
        emojiGrid.SelectionChanged += OnGridSelectionChanged;
        root.Children.Add(emojiGrid);
        Grid.SetRow(emojiGrid, row);
        root.Children.Add(emptyState);
        Grid.SetRow(emptyState, row);

        searchTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        searchTimer.Interval = TimeSpan.FromMilliseconds(180);
        searchTimer.IsRepeating = false;
        searchTimer.Tick += (_, _) => RenderEmojiGrid();
        search.TextChanged += (_, _) =>
        {
            searchTimer.Stop();
            searchTimer.Start();
        };
        categories.SelectionChanged += (_, _) =>
        {
            searchTimer.Stop();
            RenderEmojiGrid();
        };

        currentAvatarText.Text = currentAvatar;
        UpdateRecentButtons();
        Content = root;
        RenderEmojiGrid();
    }

    public void FocusSearch() => search.Focus(FocusState.Programmatic);

    private void RenderEmojiGrid()
    {
        var query = search.Text.Trim();
        var category = categories.SelectedItem?.Text ?? "All";
        var matches = Catalog
            .Where(item => category == "All" || item.Category == category)
            .Where(item => query.Length == 0
                || item.Emoji.Contains(query, StringComparison.OrdinalIgnoreCase)
                || item.Words.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        rendering = true;
        emojiGrid.ItemsSource = matches;
        emojiGrid.SelectedItem = matches.FirstOrDefault(item => item.Emoji == currentAvatar);
        rendering = false;
        emptyState.Visibility = matches.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateRecentButtons();
    }

    private void OnGridSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (rendering || emojiGrid.SelectedItem is not EmojiEntry item) return;
        ChooseEmoji(item);
    }

    private void ChooseEmoji(EmojiEntry item)
    {
        currentAvatar = item.Emoji;
        currentAvatarText.Text = currentAvatar;
        AddRecent(currentAvatar);
        UpdateRecentButtons();
        SelectCurrentEmoji();
        AvatarSelected?.Invoke(currentAvatar);
    }

    private void SelectCurrentEmoji()
    {
        if (emojiGrid.ItemsSource is not EmojiEntry[] items) return;
        rendering = true;
        emojiGrid.SelectedItem = items.FirstOrDefault(item => item.Emoji == currentAvatar);
        rendering = false;
    }

    private void AddRecent(string emoji)
    {
        if (string.IsNullOrWhiteSpace(emoji)) return;
        if (!CatalogByEmoji.TryGetValue(emoji, out var entry))
            entry = new EmojiEntry(emoji, "", "");
        recent.RemoveAll(item => item.Emoji == emoji);
        recent.Insert(0, entry);
        if (recent.Count > 12) recent.RemoveRange(12, recent.Count - 12);
    }

    private void UpdateRecentButtons()
    {
        recentButtons.Children.Clear();
        var currentIsInEmojiGrid = emojiGrid?.ItemsSource is EmojiEntry[] visible
            && visible.Any(item => item.Emoji == currentAvatar);
        foreach (var item in recent)
        {
            var selected = !currentIsInEmojiGrid && item.Emoji == currentAvatar;
            var button = new Button
            {
                Width = 44,
                Height = 44,
                MinWidth = 44,
                Padding = new Thickness(0),
                BorderThickness = new Thickness(selected ? 2 : 0),
                BorderBrush = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
                Content = new TextBlock
                {
                    Text = item.Emoji,
                    FontSize = 24,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, $"Recent avatar {item.Emoji}");
            button.Click += (_, _) => ChooseEmoji(item);
            recentButtons.Children.Add(button);
        }
    }
}
