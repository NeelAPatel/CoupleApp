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
    public event Action? SettingsRequested;
    public event Action? EditProfileRequested;
    private void OnEditProfile(object sender, RoutedEventArgs args) => EditProfileRequested?.Invoke();
    private void OnSettingsClick(object sender, RoutedEventArgs args) => SettingsRequested?.Invoke();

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

        AvatarText.Text = client.Profile.Avatar;
        MessageAvatar.Text = client.Profile.Avatar;
        MessageAvatar.Text = client.Profile.Avatar;
        PartnerNameText.Text = client.Profile.Name;
        PresenceText.Text = !client.Online ? "Unknown" : client.PartnerOnline ? "Online" : "Offline";
        PresenceDot.Fill = new Microsoft.UI.Xaml.Media.SolidColorBrush(!client.Online ? Microsoft.UI.Colors.Gray : client.PartnerOnline ? Microsoft.UI.Colors.ForestGreen : Microsoft.UI.Colors.Gray);
        ConnectionNotice.IsOpen = !client.Online || client.Error == "update_needed";
        ConnectionNotice.Message = client.Error == "update_needed" ? "Update needed. Install the latest version to send messages." : "Server offline";
        RetentionText.Visibility = !client.Online || !client.PartnerOnline || client.LastSent?.Status == SendStatus.Held ? Visibility.Visible : Visibility.Collapsed;
        ClientErrorText.Text = client.Error == "update_needed" ? "" : Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var message = client.Received;
        MessageText.Text = message?.Text ?? "No message yet";
        MessageTimestampText.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        ClearButton.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        ClockIcon.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;

        if (message is not null)
        {
            MessageTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(message.SentAt)
                .ToLocalTime()
                .ToString("MMM d, h:mm tt");
        }

        var sent = client.LastSent;
        SentRow.Visibility = sent is null ? Visibility.Collapsed : Visibility.Visible;
        SentRow.Visibility = sent is null ? Visibility.Collapsed : Visibility.Visible;
        SentBubble.Visibility = sent is null ? Visibility.Collapsed : Visibility.Visible;
        if (sent is not null)
        {
            SentMessageText.Text = sent.Text;
            SentTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(sent.SentAt).ToLocalTime().ToString("MMM d, h:mm tt");
            SendingRing.IsActive = sent.Status == SendStatus.Sending;
            SendingRing.Visibility = SendingRing.IsActive ? Visibility.Visible : Visibility.Collapsed;
            SentStatusIcon.Visibility = SendingRing.IsActive ? Visibility.Collapsed : Visibility.Visible;
            SentStatusIcon.Icon = sent.Status switch { SendStatus.Sent => FluentIcons.Common.Icon.Checkmark, SendStatus.Error => FluentIcons.Common.Icon.ErrorCircle, _ => FluentIcons.Common.Icon.Clock };
            OutgoingStatusText.Text = sent.Status switch { SendStatus.Sending => "Sending…", SendStatus.Sent => "Sent", SendStatus.Held => "Holding your message", _ => "Error" };
        }
        UpdateComposerState();
    }

    private void OnComposerTextChanged(object sender, TextChangedEventArgs args)
    {
        UpdateComposerState();
    }

    private void UpdateComposerState()
    {
        var text = ComposerTextBox.Text;
        var count = TextLimits.Count(text);
        CharacterCountText.Text = count >= 120 ? $"{count}/150" : "";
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

