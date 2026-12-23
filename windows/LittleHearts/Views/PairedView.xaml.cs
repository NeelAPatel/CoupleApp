using LittleHearts.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI.Core;
using Windows.System;

namespace LittleHearts.Views;

public sealed partial class PairedView : UserControl
{
    private CoupleClient? client;
    private string? logPath;
    private bool initialized;
    private long? receivedAt, sentAt;
    private SendStatus? sentStatus;
    private bool? presence;
    private string? ownAvatar;
    private bool sending;
    private string? flightMessage;
    private long? flightPriorSentAt;
    private TextBlock? flightOverlay;

    public event Action? SettingsRequested;
    public event Action? EditProfileRequested;
    public event Action? EditAvatarRequested;
    public event Action? LayoutMotionCompleted;
    private void OnEditProfile(object sender, RoutedEventArgs args) => EditProfileRequested?.Invoke();
    private void OnEditOwnAvatar(object sender, RoutedEventArgs args) => EditAvatarRequested?.Invoke();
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
        var currentAvatar = client.Settings.Avatar;
        if (initialized && ownAvatar != currentAvatar) Motion.Pop(OwnMessageAvatar);
        ownAvatar = currentAvatar;
        OwnMessageAvatar.Text = currentAvatar;
        PartnerNameText.Text = client.Profile.Name;
        PresenceText.Text = !client.Online ? "Unknown" : client.PartnerOnline ? "Online" : "Offline";
        var currentPresence = client.Online && client.PartnerOnline;
        var presenceBrush = new SolidColorBrush(!client.Online ? Microsoft.UI.Colors.Gray : client.PartnerOnline ? Microsoft.UI.Colors.ForestGreen : Microsoft.UI.Colors.Gray);
        if (initialized && presence != currentPresence)
            Motion.CrossFade(PresenceDot, () => PresenceDot.Fill = presenceBrush);
        else
            PresenceDot.Fill = presenceBrush;
        presence = currentPresence;
        ConnectionNotice.IsOpen = !client.Online || client.Error == "update_needed";
        ConnectionNotice.Message = client.Error == "update_needed" ? "Update needed. Install the latest version to send messages." : "Server offline";
        RetentionText.Visibility = !client.Online || !client.PartnerOnline || client.LastSent?.Status == SendStatus.Held ? Visibility.Visible : Visibility.Collapsed;
        ClientErrorText.Text = client.Error == "update_needed" ? "" : Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var message = client.Received;
        var receivedChanged = initialized && message?.SentAt != receivedAt;
        if (!initialized)
        {
            ReceivedRow.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        }
        else if (receivedChanged && message is null && ReceivedRow.Visibility == Visibility.Visible)
        {
            var rowIndex = MainPanel.Children.IndexOf(ReceivedRow);
            var following = MainPanel.Children.OfType<FrameworkElement>().Skip(rowIndex + 1);
            Motion.CollapseUp(ReceivedRow, following, () =>
            {
                ReceivedRow.Visibility = Visibility.Collapsed;
                LayoutMotionCompleted?.Invoke();
            });
        }
        else if (receivedChanged && message is not null)
        {
            ReceivedRow.Visibility = Visibility.Visible;
            Motion.Animate(ReceivedRow, 0, 0, 0, 1, true, null, true);
            Motion.Pop(AvatarText);
        }
        receivedAt = message?.SentAt;

        if (message is not null)
        {
            MessageText.Text = message.Text;
            MessageTimestampText.Visibility = Visibility.Visible;
            ClearButton.Visibility = Visibility.Visible;
            ClockIcon.Visibility = Visibility.Visible;
            MessageTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(message.SentAt)
                .ToLocalTime()
                .ToString("MMM d, h:mm tt");
        }

        var sent = client.LastSent;
        var provisionalFlight = flightMessage is not null && (sent is null || sent.SentAt == flightPriorSentAt);
        if (provisionalFlight)
        {
            SentRow.Visibility = Visibility.Visible;
            SentBubble.Visibility = Visibility.Visible;
        }
        else if (sent is null)
        {
            SentRow.Visibility = Visibility.Collapsed;
            SentBubble.Visibility = Visibility.Collapsed;
        }
        else
        {
            var isFlightMessage = flightMessage is not null && sent.Text == flightMessage && sent.SentAt != flightPriorSentAt;
            if (isFlightMessage) flightMessage = null;
            SentRow.Visibility = Visibility.Visible;
            SentBubble.Visibility = Visibility.Visible;
            if (initialized && sentAt != sent.SentAt && !isFlightMessage) Motion.Animate(SentBubble, 20, 0, 0, 1, true, null, true);
            if (initialized && sentAt == sent.SentAt && sentStatus == SendStatus.Sending && sent.Status == SendStatus.Sent) Motion.Pop(SentStatusIcon);
            SentMessageText.Text = sent.Text;
            SentTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(sent.SentAt).ToLocalTime().ToString("MMM d, h:mm tt");
            SendingRing.IsActive = sent.Status == SendStatus.Sending;
            SendingRing.Visibility = SendingRing.IsActive ? Visibility.Visible : Visibility.Collapsed;
            SentStatusIcon.Visibility = SendingRing.IsActive ? Visibility.Collapsed : Visibility.Visible;
            SentStatusIcon.Icon = sent.Status switch { SendStatus.Sent => FluentIcons.Common.Icon.Checkmark, SendStatus.Error => FluentIcons.Common.Icon.ErrorCircle, _ => FluentIcons.Common.Icon.Clock };
            OutgoingStatusText.Text = sent.Status switch { SendStatus.Sending => "Sending…", SendStatus.Sent => "Sent", SendStatus.Held => "Holding your message", _ => "Error" };
        }
        if (!provisionalFlight)
        {
            sentAt = sent?.SentAt;
            sentStatus = sent?.Status;
        }
        initialized = true;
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
        CharacterCountText.Visibility = count >= 120 ? Visibility.Visible : Visibility.Collapsed;
        SendButton.IsEnabled = client?.State == ClientState.Paired
            && !sending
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
        if (client is null || client.Outgoing is not null || sending)
        {
            return;
        }

        var originalText = ComposerTextBox.Text;
        var message = originalText.Trim();

        if (string.IsNullOrWhiteSpace(message) || !TextLimits.IsValid(message))
        {
            return;
        }

        sending = true;
        UpdateComposerState();
        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            StartSendFlight(message);
            ComposerTextBox.Text = string.Empty;
            await client.SendMessageAsync(message);
        }
        catch (Exception)
        {
            CancelSendFlight();
            ComposerTextBox.Text = originalText;
            ActionErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            sending = false;
            UpdateComposerState();
        }
    }

    private void StartSendFlight(string message)
    {
        flightMessage = message;
        flightPriorSentAt = sentAt;
        SentRow.Visibility = Visibility.Visible;
        SentBubble.Visibility = Visibility.Visible;
        SentBubble.Opacity = 1;
        SentMessageText.Text = message;
        SentMessageText.Opacity = 0;
        SentTimestampText.Text = DateTimeOffset.Now.ToString("MMM d, h:mm tt");
        SendingRing.IsActive = true;
        SendingRing.Visibility = Visibility.Visible;
        SentStatusIcon.Visibility = Visibility.Collapsed;
        OutgoingStatusText.Text = "Sending…";
        MainPanel.UpdateLayout();

        var source = ComposerTextBox.TransformToVisual(this).TransformPoint(new Point(ComposerTextBox.Padding.Left + 2, ComposerTextBox.Padding.Top + 8));
        var destination = SentMessageText.TransformToVisual(this).TransformPoint(new Point(0, 0));
        var overlay = new TextBlock
        {
            Text = message,
            FontSize = SentMessageText.FontSize,
            Foreground = SentMessageText.Foreground,
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 60,
            Width = Math.Max(40, SentMessageText.ActualWidth),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(overlay, 0);
        Canvas.SetTop(overlay, 0);
        MotionLayer.Children.Add(overlay);
        flightOverlay = overlay;
        Motion.Fly(overlay, source, destination, () =>
        {
            if (ReferenceEquals(flightOverlay, overlay)) flightOverlay = null;
            MotionLayer.Children.Remove(overlay);
            SentMessageText.Opacity = 1;
        });
    }

    private void CancelSendFlight()
    {
        flightMessage = null;
        if (flightOverlay is { } overlay)
        {
            Motion.Stop(overlay);
            MotionLayer.Children.Remove(overlay);
            flightOverlay = null;
        }
        SentMessageText.Opacity = 1;
        Update();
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

