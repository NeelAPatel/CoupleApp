using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    Paired,
    Settings
}

public enum AvatarPickerTarget { Own, Partner }

public enum PanelStateBucket
{
    Unpaired,
    Pairing,
    Paired,
    Unlinking
}

public sealed class PanelPageContext(CoupleClient client, XamlFrame frame, string logPath, string profile)
{
    public CoupleClient Client { get; } = client;
    public XamlFrame Frame { get; } = frame;
    public string LogPath { get; } = logPath;
    public string Profile { get; } = profile;
    public string? NameDraft { get; set; }
    public string? AvatarDraft { get; set; }
    public AvatarPickerTarget AvatarTarget { get; set; } = AvatarPickerTarget.Own;
    public bool AvatarReturnPending { get; private set; }
    public bool SettingsAvatarPending { get; private set; }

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
        if (Frame.Content is SettingsPage settings && Frame.BackStack.LastOrDefault()?.SourcePageType == typeof(PairedPage))
            PrepareSettingsAvatar(settings.SettingsAvatar);
        Frame.GoBack();
    }

    public void NavigateToSettings(UIElement? source)
    {
        PrepareSettingsAvatar(source);
        Navigate(PanelPageRoute.Settings, drillIn: true);
    }

    private void PrepareSettingsAvatar(UIElement? source)
    {
        SettingsAvatarPending = IsAnimationElementReady(source) && new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
        if (SettingsAvatarPending && source is not null)
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("settingsAvatar", source);
    }

    public void StartSettingsAvatar(UIElement? target)
    {
        if (!SettingsAvatarPending) return;
        SettingsAvatarPending = false;
        var animation = ConnectedAnimationService.GetForCurrentView().GetAnimation("settingsAvatar");
        if (target is not null && IsAnimationElementReady(target)) animation?.TryStart(target);
    }

    private static bool IsAnimationElementReady(UIElement? element) =>
        element is FrameworkElement { IsLoaded: true, Visibility: Visibility.Visible, ActualWidth: > 0, ActualHeight: > 0 };

    public void NavigateToAvatarPicker(UIElement source, AvatarPickerTarget target)
    {
        ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("avatar", source);
        AvatarTarget = target;
        AvatarReturnPending = false;
        Frame.Navigate(PageType(PanelPageRoute.AvatarPicker), this, new SuppressNavigationTransitionInfo());
    }

    public void ReturnFromAvatarPicker(UIElement source)
    {
        ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("avatar", source);
        AvatarReturnPending = true;
        if (Frame.CanGoBack) Frame.GoBack(new SuppressNavigationTransitionInfo());
    }

    public void StartAvatarPickerAnimation(UIElement target) =>
        ConnectedAnimationService.GetForCurrentView().GetAnimation("avatar")?.TryStart(target);

    public void StartAvatarReturn(UIElement? target)
    {
        if (!AvatarReturnPending || target is null) return;
        AvatarReturnPending = false;
        var animation = ConnectedAnimationService.GetForCurrentView().GetAnimation("avatar");
        if (animation is null) return;
        animation.Configuration = new DirectConnectedAnimationConfiguration();
        animation.TryStart(target);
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
        PanelPageRoute.Settings => typeof(SettingsPage),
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
    protected virtual UIElement? AvatarAnimationTarget => null;
    protected virtual UIElement? SettingsAvatarTarget => null;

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
        Services.StartSettingsAvatar(SettingsAvatarTarget);
        DispatcherQueue.TryEnqueue(FocusOnArrival);
        if (e.NavigationMode == Microsoft.UI.Xaml.Navigation.NavigationMode.Back)
            Services.StartAvatarReturn(AvatarAnimationTarget);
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
    private string currentAvatar;
    private Action? render;
    public event Action<string, UIElement>? AvatarSelected;
    public UIElement AvatarAnimationElement => currentAvatarText;

    public void SetCurrentAvatar(string avatar)
    {
        currentAvatar = avatar;
        currentAvatarText.Text = avatar;
        render?.Invoke();
    }

    public AvatarPickerView(string currentAvatar)
    {
        this.currentAvatar = currentAvatar;
        var root = new StackPanel { Spacing = 12 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        header.Children.Add(new Border { Width = 84, Height = 84, CornerRadius = new CornerRadius(42), Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], Child = currentAvatarText });
        header.Children.Add(new TextBlock { Text = "Choose avatar", FontSize = 20, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(header);
        var search = new TextBox { PlaceholderText = "Search emoji" };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(search, "Search emoji");
        root.Children.Add(search);
        var categories = new SelectorBar();
        foreach (var category in new[] { "All", "Animals", "Nature", "Faces", "Hearts" })
            categories.Items.Add(new SelectorBarItem { Text = category });
        root.Children.Add(categories);
        var results = new StackPanel { Spacing = 8 };
        root.Children.Add(results);

        void Render()
        {
            results.Children.Clear();
            var query = search.Text.Trim();
            var category = categories.SelectedItem?.Text ?? "All";
            void AddGrid(string title, IEnumerable<string> values)
            {
                var items = values.ToArray();
                results.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                var grid = new GridView { IsItemClickEnabled = true, SelectionMode = ListViewSelectionMode.None, MaxHeight = 230, ItemsSource = items };
                grid.ItemClick += (_, args) =>
                {
                    if (grid.ContainerFromItem(args.ClickedItem) is UIElement source)
                        AvatarSelected?.Invoke((string)args.ClickedItem, source);
                };
                results.Children.Add(grid);
            }

            if (query.Length == 0) AddGrid("Recent", new[] { this.currentAvatar }.Concat(recent).Distinct());
            var matches = Groups.Where(group => category == "All" || group.Key == category)
                .SelectMany(group => group.Value.Where(value => (group.Key + " " + value).Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            if (matches.Length == 0) results.Children.Add(new TextBlock { Text = "No matching emoji." });
            else AddGrid("Emoji", matches);
        }

        search.TextChanged += (_, _) => Render();
        categories.SelectionChanged += (_, _) => Render();
        categories.SelectedItem = categories.Items[0];
        render = Render;
        currentAvatarText.Text = currentAvatar;
        Render();
        Content = root;
    }
}

