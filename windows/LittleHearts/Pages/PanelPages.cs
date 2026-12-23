using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media.Animation;
using XamlFrame = Microsoft.UI.Xaml.Controls.Frame;

namespace LittleHearts.Pages;

public enum PanelPageRoute
{
    FirstRun,
    EnterCode,
    YourCode,
    ConfirmPair,
    NamePartner,
    EditPartner,
    AvatarPicker,
    Paired
}

public enum AvatarPickerTarget { Own, Partner }

public enum PanelStateBucket
{
    Unpaired,
    Pairing,
    Paired,
    Unlinking
}

public sealed class PanelPageContext(CoupleClient client, XamlFrame frame, string logPath, string profile, Action showSettings)
{
    public CoupleClient Client { get; } = client;
    public XamlFrame Frame { get; } = frame;
    public string LogPath { get; } = logPath;
    public string Profile { get; } = profile;
    public string? NameDraft { get; set; }
    public string? AvatarDraft { get; set; }
    public AvatarPickerTarget AvatarTarget { get; set; } = AvatarPickerTarget.Own;
    public void Navigate(PanelPageRoute route, bool drillIn = false)
    {
        if (Frame.Content is PanelPage current && current.Route == route) return;
        NavigationTransitionInfo transition = drillIn
            ? new DrillInNavigationTransitionInfo()
            : new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight };
        Frame.Navigate(PageType(route), this, transition);
    }

    public void GoBack()
    {
        if (!Frame.CanGoBack) return;
        Frame.GoBack();
    }

    public void NavigateToSettings() => showSettings();

    public void NavigateToAvatarPicker(AvatarPickerTarget target)
    {
        AvatarTarget = target;
        Navigate(PanelPageRoute.AvatarPicker, drillIn: true);
    }

    public static Type PageType(PanelPageRoute route) => route switch
    {
        PanelPageRoute.FirstRun => typeof(FirstRunPage),
        PanelPageRoute.EnterCode => typeof(EnterCodePage),
        PanelPageRoute.YourCode => typeof(YourCodePage),
        PanelPageRoute.ConfirmPair => typeof(ConfirmPairPage),
        PanelPageRoute.NamePartner => typeof(NamePartnerPage),
        PanelPageRoute.EditPartner => typeof(EditPartnerPage),
        PanelPageRoute.AvatarPicker => typeof(AvatarPickerPage),
        PanelPageRoute.Paired => typeof(PairedPage),
        _ => throw new ArgumentOutOfRangeException(nameof(route))
    };
}

public abstract class PanelPage : Page
{
    private bool built;
    protected PanelPageContext Services { get; private set; } = null!;
    public abstract PanelPageRoute Route { get; }
    public virtual bool HasBackButton => false;
    public virtual void RequestBack() => Services.GoBack();

    protected PanelPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Enabled;
        // Lets the page itself take focus on arrival, so no button shows a focus ring.
        IsTabStop = true;
        UseSystemFocusVisuals = false;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        if (e.Parameter is not PanelPageContext services)
            throw new InvalidOperationException($"{GetType().Name} requires a {nameof(PanelPageContext)} navigation parameter.");
        Services = services;
        if (!built)
        {
            var pageContent = (Grid)((ScrollViewer)Content).Content;
            pageContent.Children.Add(BuildContent());
            built = true;
        }
        Refresh();
        DispatcherQueue.TryEnqueue(FocusOnArrival);
        base.OnNavigatedTo(e);
    }

    protected virtual void FocusOnArrival() => Focus(FocusState.Programmatic);
    public virtual void PanelOpened() { }
    protected abstract UIElement BuildContent();
    public virtual void Refresh() { }
}

public sealed class ConfirmPairView : UserControl
{
    private readonly CoupleClient client;
    private readonly TextBlock emoji = new() { FontSize = 40, CharacterSpacing = 120, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock clientError = new() { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
    private readonly TextBlock actionError = new() { Text = "Please try again.", Visibility = Visibility.Collapsed };
    private readonly StackPanel waiting = new() { Orientation = Orientation.Horizontal, Spacing = 8, Visibility = Visibility.Collapsed };
    private readonly Button mismatch = new() { Content = "They don't match" };
    private readonly Button confirm = new() { Content = "Confirm pair", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
    private bool confirmationSent;

    public ConfirmPairView(CoupleClient client)
    {
        this.client = client;
        var root = new StackPanel { Spacing = 12 };
        root.Children.Add(clientError);
        root.Children.Add(actionError);
        root.Children.Add(new TextBlock { Text = "Confirm pair", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        root.Children.Add(new TextBlock { Text = "Ask your partner: do these emoji match?", FontSize = 16 });
        root.Children.Add(emoji);
        waiting.Children.Add(new ProgressRing { Width = 16, Height = 16, MinWidth = 16, MinHeight = 16, IsActive = true });
        waiting.Children.Add(new TextBlock { Text = "Waiting for your partner…" });
        root.Children.Add(waiting);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(mismatch);
        actions.Children.Add(confirm);
        root.Children.Add(actions);
        Content = root;
        mismatch.Click += OnCancel;
        confirm.Click += OnConfirm;
        Update();
    }

    public void Update()
    {
        if (client.State != ClientState.Comparing) confirmationSent = false;
        clientError.Text = Helpers.Error(client.Error);
        clientError.Visibility = string.IsNullOrEmpty(clientError.Text) ? Visibility.Collapsed : Visibility.Visible;
        emoji.Text = string.Join("  ", client.Emoji);
        waiting.Visibility = confirmationSent ? Visibility.Visible : Visibility.Collapsed;
        confirm.IsEnabled = mismatch.IsEnabled = !confirmationSent;
    }

    private async void OnConfirm(object sender, RoutedEventArgs e)
    {
        confirmationSent = true;
        Update();
        await Run(client.ConfirmAsync);
        Update();
    }

    private async void OnCancel(object sender, RoutedEventArgs e) => await Run(client.CancelAsync);

    private async Task Run(Func<Task> action)
    {
        actionError.Visibility = Visibility.Collapsed;
        try { await action(); }
        catch (Exception) { actionError.Visibility = Visibility.Visible; }
    }
}

public sealed class AvatarPickerView : UserControl
{
    private static readonly Dictionary<string, string[]> Groups = new()
    {
        ["Animals"] = ["🐻", "🐱", "🐰", "🐼", "🦊", "🐸", "🐝", "🐶"],
        ["Nature"] = ["🌷", "🌻", "🌙", "⭐", "🌈", "🍀"],
        ["Faces"] = ["😊", "🥰", "😎", "😍", "🤗", "😺"],
        ["Hearts"] = ["❤️", "💖", "💜", "💛", "💚", "🩷"]
    };
    private readonly List<string> recent = new() { "🐻", "🐱" };
    private readonly TextBlock currentAvatarText = new() { FontSize = 48, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel results = new() { Spacing = 8 };
    private string currentAvatar;
    private GridView? recentGrid;
    private GridView? emojiGrid;
    private TextBox search = null!;
    private SelectorBar categories = null!;
    private bool rendering;
    public event Action<string>? AvatarSelected;

    public void FocusSearch() => search.Focus(FocusState.Programmatic);

    private static readonly DataTemplate EmojiTemplate = (DataTemplate)XamlReader.Load("""
        <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
            <Grid Width="48" Height="48">
                <TextBlock Text="{Binding}" FontSize="28" HorizontalAlignment="Center" VerticalAlignment="Center" />
            </Grid>
        </DataTemplate>
        """);

    public void SetCurrentAvatar(string avatar)
    {
        currentAvatar = avatar;
        currentAvatarText.Text = avatar;
        if (!string.IsNullOrWhiteSpace(avatar))
        {
            recent.Remove(avatar);
            recent.Insert(0, avatar);
            if (recent.Count > 12) recent.RemoveRange(12, recent.Count - 12);
        }
        Render();
    }

    public AvatarPickerView(string currentAvatar, bool showHeader = true)
    {
        this.currentAvatar = currentAvatar;
        if (!string.IsNullOrWhiteSpace(currentAvatar)) recent.Insert(0, currentAvatar);
        var root = new StackPanel { Spacing = 12 };
        if (showHeader)
        {
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            header.Children.Add(new Border { Width = 84, Height = 84, CornerRadius = new CornerRadius(42), Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], Child = currentAvatarText });
            header.Children.Add(new TextBlock { Text = "Choose avatar", FontSize = 20, VerticalAlignment = VerticalAlignment.Center });
            root.Children.Add(header);
        }
        search = new TextBox { PlaceholderText = "Search emoji" };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(search, "Search emoji");
        root.Children.Add(search);
        categories = new SelectorBar();
        foreach (var category in new[] { "All", "Animals", "Nature", "Faces", "Hearts" })
            categories.Items.Add(new SelectorBarItem { Text = category });
        root.Children.Add(categories);
        root.Children.Add(results);
        search.TextChanged += (_, _) => Render();
        categories.SelectionChanged += (_, _) => Render();
        categories.SelectedItem = categories.Items[0];
        currentAvatarText.Text = currentAvatar;
        Render();
        Content = root;
    }

    private void Render()
    {
        if (search is null || categories is null) return;
        rendering = true;
        results.Children.Clear();
        recentGrid = null;
        emojiGrid = null;
        var query = search.Text.Trim();
        var category = categories.SelectedItem?.Text ?? "All";

        var recentMatches = recent
            .Where(value => ("Recent " + value).Contains(query, StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToArray();
        if (recentMatches.Length > 0)
            recentGrid = AddGrid("Recent", recentMatches);

        var matches = Groups
            .Where(group => category == "All" || group.Key == category)
            .SelectMany(group => group.Value.Where(value => (group.Key + " " + value).Contains(query, StringComparison.OrdinalIgnoreCase)))
            .Distinct()
            .ToArray();
        if (matches.Length == 0)
        {
            results.Children.Add(new TextBlock { Text = "No matching emoji." });
        }
        else
        {
            emojiGrid = AddGrid("Emoji", matches);
        }

        SelectCurrent(recentGrid, emojiGrid);
        rendering = false;
    }

    private GridView AddGrid(string title, string[] items)
    {
        results.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var grid = new GridView
        {
            IsItemClickEnabled = false,
            SelectionMode = ListViewSelectionMode.Single,
            MaxHeight = 230,
            ItemsSource = items,
            ItemTemplate = EmojiTemplate
        };
        grid.ContainerContentChanging += (_, args) =>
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
        grid.SelectionChanged += OnGridSelectionChanged;
        results.Children.Add(grid);
        return grid;
    }

    private void OnGridSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (rendering || sender is not GridView selectedGrid || selectedGrid.SelectedItem is not string avatar) return;
        rendering = true;
        var otherGrid = ReferenceEquals(selectedGrid, recentGrid) ? emojiGrid : recentGrid;
        if (otherGrid is not null) otherGrid.SelectedItem = null;
        currentAvatar = avatar;
        currentAvatarText.Text = avatar;
        recent.Remove(avatar);
        recent.Insert(0, avatar);
        if (recent.Count > 12) recent.RemoveRange(12, recent.Count - 12);
        if (search.Text.Length == 0 && !ReferenceEquals(selectedGrid, recentGrid))
            Render();
        rendering = false;
        AvatarSelected?.Invoke(avatar);
    }

    private void SelectCurrent(GridView? first, GridView? second)
    {
        if (first is not null && ((string[])first.ItemsSource).Contains(currentAvatar))
        {
            first.SelectedItem = currentAvatar;
            if (second is not null) second.SelectedItem = null;
        }
        else if (second is not null && ((string[])second.ItemsSource).Contains(currentAvatar))
        {
            second.SelectedItem = currentAvatar;
        }
    }
}

