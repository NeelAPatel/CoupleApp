using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class EnterCodePage : PanelPage
{
    public EnterCodePage() => InitializeComponent();

    private CodeEntry? codeEntry;
    private TextBlock? clientError;
    private TextBlock? actionError;
    private TextBlock? prompt;
    private Button? connect;
    public override PanelPageRoute Route => PanelPageRoute.EnterCode;

    protected override UIElement BuildContent()
    {
        codeEntry = new CodeEntry();
        codeEntry.Loaded += (_, _) => TryFocusInput();
        clientError = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"], TextWrapping = TextWrapping.Wrap };
        actionError = new TextBlock { Text = "Please try again.", Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"], Visibility = Visibility.Collapsed };
        prompt = new TextBlock { Text = "Use the six-character code from your partner.", HorizontalAlignment = HorizontalAlignment.Center };
        connect = new Button { Content = "Connect", HorizontalAlignment = HorizontalAlignment.Center, Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        connect.Click += OnConnect;
        var back = new Button { Style = (Style)Application.Current.Resources["NavigationBackButtonNormalStyle"], HorizontalAlignment = HorizontalAlignment.Left };
        ToolTipService.SetToolTip(back, "Back");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(back, "Back");
        back.Click += OnCancel;
        var heading = new TextBlock { Text = "Enter code", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
        return new StackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children = { back, clientError, actionError, heading, prompt, codeEntry, connect }
        };
    }

    private async void OnConnect(object sender, RoutedEventArgs e)
    {
        if (Services.Client.State == ClientState.Joining) return;
        actionError!.Visibility = Visibility.Collapsed;
        try { await Services.Client.JoinAsync(codeEntry!.Text); }
        catch (Exception) { actionError.Visibility = Visibility.Visible; }
        Refresh();
    }

    private async void OnCancel(object sender, RoutedEventArgs e)
    {
        if (Services.Client.State == ClientState.Joining)
        {
            try { await Services.Client.CancelAsync(); }
            catch (Exception) { actionError!.Visibility = Visibility.Visible; }
        }
        else Services.GoBack();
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
        if (!focusPending || codeEntry?.IsEnabled != true || !codeEntry.IsLoaded) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (focusPending && codeEntry?.IsEnabled == true && codeEntry.IsLoaded && codeEntry.FocusInput())
                focusPending = false;
        });
    }

    public override void Refresh()
    {
        if (codeEntry is null) return;
        var joining = Services.Client.State == ClientState.Joining;
        clientError!.Text = Helpers.Error(Services.Client.Error);
        clientError.Visibility = string.IsNullOrEmpty(clientError.Text) ? Visibility.Collapsed : Visibility.Visible;
        prompt!.Text = joining ? "Waiting for your partner…" : "Use the six-character code from your partner.";
        codeEntry.IsEnabled = Services.Client.Online && !joining;
        TryFocusInput();
        connect!.Content = joining ? "Waiting…" : "Connect";
        connect.IsEnabled = Services.Client.Online && !joining;
    }
}
