using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class PairingView : UserControl
{
    private CoupleClient? client;
    private bool confirmationSent;
    private FrameworkElement? activePanel;
    public event Action<FrameworkElement, FrameworkElement, bool>? TransitionRequested;

    public PairingView()
    {
        InitializeComponent();
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (_, _) => UpdateExpiry();
        timer.Start();
    }

    public void Initialize(CoupleClient coupleClient)
    {
        client = coupleClient;
        Update();
    }

    public void Update()
    {
        if (client is null)
        {
            return;
        }

        if (client.State != ClientState.Comparing)
        {
            confirmationSent = false;
        }

        ClientErrorText.Text = Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        FrameworkElement? nextPanel = client.State switch
        {
            ClientState.Creating => CodePanel,
            ClientState.Joining => WaitingPanel,
            ClientState.Comparing => ComparingPanel,
            _ => null
        };

        if (nextPanel is not null) ChangePanel(nextPanel, true);

        PairingCodeText.Text = Helpers.FormatCode(client.Code);
        UpdateExpiry();
        NewCodeButton.IsEnabled = client.Online;
        EmojiText.Text = string.Join("  ", client.Emoji);

        ConfirmationWaitingText.Visibility = confirmationSent ? Visibility.Visible : Visibility.Collapsed;
        ConfirmButton.IsEnabled = !confirmationSent;
        MismatchButton.IsEnabled = !confirmationSent;
    }

    private void ChangePanel(FrameworkElement next, bool forward)
    {
        if (activePanel == next) return;
        var previous = activePanel;
        activePanel = next;
        if (previous is null)
        {
            CodePanel.Visibility = CodePanel == next ? Visibility.Visible : Visibility.Collapsed;
            WaitingPanel.Visibility = WaitingPanel == next ? Visibility.Visible : Visibility.Collapsed;
            ComparingPanel.Visibility = ComparingPanel == next ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        if (TransitionRequested is { } transition) transition(previous, next, forward);
        else
        {
            previous.Visibility = Visibility.Collapsed;
            next.Visibility = Visibility.Visible;
        }
    }

    private void UpdateExpiry()
    {
        if (client?.ExpiresAt is long expiry)
        {
            var seconds = Math.Max(0, (int)Math.Ceiling((DateTimeOffset.FromUnixTimeMilliseconds(expiry) - DateTimeOffset.UtcNow).TotalSeconds));
            ExpiryText.Text = $"Expires in {seconds / 60}:{seconds % 60:00}";
        }
        else ExpiryText.Text = "Creating your code…";
    }
    private void OnCopyClick(object sender, RoutedEventArgs args)
    {
        if (string.IsNullOrEmpty(client?.Code)) return;
        var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
        data.SetText(client.Code);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
    }

    private async void OnNewCodeClick(object sender, RoutedEventArgs args)
    {
        await RunActionAsync(client!.CreateAsync);
    }

    private async void OnConfirmClick(object sender, RoutedEventArgs args)
    {
        confirmationSent = true;
        Update();
        await RunActionAsync(client!.ConfirmAsync);
        Update();
    }

    private async void OnCancelClick(object sender, RoutedEventArgs args)
    {
        await RunActionAsync(client!.CancelAsync);
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            await action();
        }
        catch (Exception)
        {
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }
}

