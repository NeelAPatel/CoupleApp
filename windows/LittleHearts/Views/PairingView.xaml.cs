using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class PairingView : UserControl
{
    private CoupleClient? client;
    private bool confirmationSent;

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

        CodePanel.Visibility = client.State == ClientState.Creating
            ? Visibility.Visible
            : Visibility.Collapsed;
        WaitingPanel.Visibility = client.State == ClientState.Joining
            ? Visibility.Visible
            : Visibility.Collapsed;
        ComparingPanel.Visibility = client.State == ClientState.Comparing
            ? Visibility.Visible
            : Visibility.Collapsed;

        TitleText.Text = client.State == ClientState.Comparing ? "Confirm pair" : "Your code";
        PairingCodeText.Text = Helpers.FormatCode(client.Code);
        UpdateExpiry();
        NewCodeButton.IsEnabled = client.Online;
        EmojiText.Text = string.Join("  ", client.Emoji);

        ConfirmationWaitingText.Visibility = confirmationSent ? Visibility.Visible : Visibility.Collapsed;
        ConfirmButton.IsEnabled = !confirmationSent;
        MismatchButton.IsEnabled = !confirmationSent;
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

