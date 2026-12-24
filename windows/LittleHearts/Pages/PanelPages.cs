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
    AvatarPicker,
    Paired
}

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

    public void NavigateToAvatarPicker()
    {
        Navigate(PanelPageRoute.AvatarPicker, drillIn: true);
    }

    public static Type PageType(PanelPageRoute route) => route switch
    {
        PanelPageRoute.FirstRun => typeof(FirstRunPage),
        PanelPageRoute.EnterCode => typeof(EnterCodePage),
        PanelPageRoute.YourCode => typeof(YourCodePage),
        PanelPageRoute.ConfirmPair => typeof(ConfirmPairPage),
        PanelPageRoute.NamePartner => typeof(NamePartnerPage),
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
            var pageContent = Content switch
            {
                ScrollViewer { Content: Grid scrollContent } => scrollContent,
                Grid gridContent => gridContent,
                _ => throw new InvalidOperationException($"{GetType().Name} must contain a page Grid, optionally inside a ScrollViewer.")
            };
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
        var startOver = new Button { Content = "Start over" };
        startOver.Click += OnCancel;
        actions.Children.Add(mismatch);
        actions.Children.Add(confirm);
        var actionRow = new Grid();
        actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        actionRow.Children.Add(startOver);
        Grid.SetColumn(actions, 1);
        actionRow.Children.Add(actions);
        root.Children.Add(actionRow);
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
