using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class EnterCodePage : PanelPage
{
    public EnterCodePage()
    {
        InitializeComponent();
        // Kept cached so the typed code stays visible while joining; OnNavigatedTo clears it once unpaired.
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Enabled;
    }

    private CodeEntry? codeEntry;
    private TextBlock? clientError;
    private TextBlock? actionError;
    private TextBlock? prompt;
    private Button? connect;
    public override PanelPageRoute Route => PanelPageRoute.EnterCode;
    public override bool HasBackButton => false;

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (Services.Client.State == ClientState.Unpaired)
            codeEntry?.Clear();
    }

    protected override UIElement BuildContent()
    {
        codeEntry = new CodeEntry();
        codeEntry.TextChanged += (_, _) => Refresh();
        codeEntry.Submitted += (_, _) => { if (connect?.IsEnabled == true) OnConnect(connect, new RoutedEventArgs()); };
        codeEntry.Loaded += (_, _) => TryFocusInput();
        clientError = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"], TextWrapping = TextWrapping.Wrap };
        actionError = new TextBlock { Text = "Please try again.", Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"], Visibility = Visibility.Collapsed };
        prompt = new TextBlock { Text = "Use the six-character code from your partner.", HorizontalAlignment = HorizontalAlignment.Left };
        connect = new Button { Content = "Connect", HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        connect.Click += OnConnect;
        var heading = new TextBlock { Text = "Enter code", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Left };
        var back = new Button { Content = "Back", Style = (Style)Application.Current.Resources["SubtleButtonStyle"] };
        back.Click += (_, _) => RequestBack();
        var actions = new Grid();
        actions.Children.Add(back);
        actions.Children.Add(connect);
        return new StackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children = { clientError, actionError, heading, prompt, codeEntry, actions }
        };
    }

    private async void OnConnect(object sender, RoutedEventArgs e)
    {
        if (Services.Client.State == ClientState.Joining || !Services.Client.Online || codeEntry?.Text.Length != 6)
            return;
        actionError!.Visibility = Visibility.Collapsed;
        try
        {
            await Services.Client.JoinAsync(codeEntry!.Text);
        }
        catch (Exception) { actionError.Visibility = Visibility.Visible; }
        Refresh();
    }

    public override async void RequestBack()
    {
        if (Services.Client.State == ClientState.Joining)
        {
            try
            {
                await Services.Client.CancelAsync();
            }
            catch (Exception) { actionError!.Visibility = Visibility.Visible; }
        }
        else
            Services.GoBack();
    }

    private bool focusPending;
    protected override void FocusOnArrival() => RequestInputFocus();
    public override void PanelOpened() => RequestInputFocus();
    private void RequestInputFocus()
    {
        focusPending = true;
        TryFocusInput();
    }
    private void TryFocusInput()
    {
        if (!focusPending || codeEntry?.IsEnabled != true || !codeEntry.IsLoaded)
            return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (focusPending && codeEntry?.IsEnabled == true && codeEntry.IsLoaded && codeEntry.FocusInput())
                focusPending = false;
        });
    }

    public override void Refresh()
    {
        if (codeEntry is null)
            return;
        var joining = Services.Client.State == ClientState.Joining;
        clientError!.Text = Helpers.Error(Services.Client.Error);
        clientError.Visibility = string.IsNullOrEmpty(clientError.Text) ? Visibility.Collapsed : Visibility.Visible;
        prompt!.Text = joining ? "Waiting for your partner…" : "Use the six-character code from your partner.";
        codeEntry.IsEnabled = Services.Client.Online && !joining;
        TryFocusInput();
        connect!.Content = joining ? "Waiting…" : "Connect";
        connect.IsEnabled = Services.Client.Online && !joining && codeEntry.Text.Length == 6;
    }
}
