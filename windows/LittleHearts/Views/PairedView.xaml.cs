using LittleHearts.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.UI.Core;
using Windows.System;

namespace LittleHearts.Views;

public sealed partial class PairedView : UserControl
{
    private CoupleClient? client;
    private string? logPath;
    private bool confirmingUnlink;

    public PairedView()
    {
        InitializeComponent();
    }

    public void Initialize(CoupleClient coupleClient, string path)
    {
        client = coupleClient;
        logPath = path;
        Update();
    }

    public void Update()
    {
        if (client is null)
        {
            return;
        }

        var unlinkPending = client.State == ClientState.UnlinkPending;
        MainPanel.Visibility = unlinkPending ? Visibility.Collapsed : Visibility.Visible;
        UnlinkingPanel.Visibility = unlinkPending ? Visibility.Visible : Visibility.Collapsed;

        if (unlinkPending)
        {
            return;
        }

        ConnectionStatusText.Text = client.Online ? "Connected" : "Connecting…";
        var supportId = client.SupportId;
        SupportIdText.Text = supportId is { Length: 6 }
            ? $"Support ID {supportId[..3]}-{supportId[3..]}"
            : string.Empty;
        SupportIdText.Visibility = supportId is { Length: 6 }
            ? Visibility.Visible
            : Visibility.Collapsed;
        ClientErrorText.Text = Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var message = client.Received;
        MessageText.Text = message?.Text ?? "No message yet";
        MessageTimestampText.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        ClearButton.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;

        if (message is not null)
        {
            MessageTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(message.SentAt)
                .ToLocalTime()
                .ToString("MMM d, h:mm tt");
        }

        OutgoingStatusText.Visibility = client.Outgoing is null
            ? Visibility.Collapsed
            : Visibility.Visible;
        UnlinkConfirmationPanel.Visibility = confirmingUnlink
            ? Visibility.Visible
            : Visibility.Collapsed;
        UpdateComposerState();
    }

    public void BeginUnlinkConfirmation()
    {
        confirmingUnlink = true;
        ActionErrorText.Visibility = Visibility.Collapsed;
        Update();
    }

    private void OnComposerTextChanged(object sender, TextChangedEventArgs args)
    {
        UpdateComposerState();
    }

    private void UpdateComposerState()
    {
        var text = ComposerTextBox.Text;
        CharacterCountText.Text = $"{TextLimits.Count(text)} / 150";
        SendButton.IsEnabled = client?.State == ClientState.Paired
            && client.Outgoing is null
            && !string.IsNullOrWhiteSpace(text)
            && TextLimits.IsValid(text);
    }

    private void OnComposerKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter)
        {
            return;
        }

        var shiftDown = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
            .HasFlag(CoreVirtualKeyStates.Down);

        if (!shiftDown)
        {
            args.Handled = true;
            _ = SendMessageAsync();
        }
    }

    private async void OnSendClick(object sender, RoutedEventArgs args)
    {
        await SendMessageAsync();
    }

    private async Task SendMessageAsync()
    {
        if (client is null || client.Outgoing is not null)
        {
            return;
        }

        var message = ComposerTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(message) || !TextLimits.IsValid(message))
        {
            return;
        }

        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            await client.SendMessageAsync(message);
            ComposerTextBox.Text = string.Empty;
        }
        catch (Exception)
        {
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }

    private async void OnClearClick(object sender, RoutedEventArgs args)
    {
        if (client?.Received is null)
        {
            return;
        }

        await RunActionAsync(client.ClearAsync);
    }

    private void OnStartUnlinkClick(object sender, RoutedEventArgs args)
    {
        BeginUnlinkConfirmation();
    }

    private async void OnConfirmUnlinkClick(object sender, RoutedEventArgs args)
    {
        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            await client!.UnlinkAsync();
            confirmingUnlink = false;
        }
        catch (Exception)
        {
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }

    private void OnCancelUnlinkClick(object sender, RoutedEventArgs args)
    {
        confirmingUnlink = false;
        ActionErrorText.Visibility = Visibility.Collapsed;
        Update();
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

    private void OnSendLogClick(object sender, RoutedEventArgs args)
    {
        Helpers.OpenLog(logPath);
    }
}
