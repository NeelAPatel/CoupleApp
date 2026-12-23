using LittleHearts.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.Core;
using Windows.System;
using Windows.UI.ViewManagement;

namespace LittleHearts.Views;

public sealed partial class PairedView : UserControl
{
    private CoupleClient? client;
    private string? logPath;
    private long? sentAt;
    private bool sending;
    private bool composing;
    private bool receivedPointerOver;
    private string? flightMessage;
    private long? flightPriorSentAt;
    private readonly AvatarEditor partnerAvatarEditor = new(48, "partner");

    public event Action? SettingsRequested;
    public event Action? EditProfileRequested;
    public event Action? EditOwnAvatarRequested;
    public UIElement AvatarAnimationElement => partnerAvatarEditor.AnimationElement;
    public UIElement OwnAvatarAnimationElement => OwnMessageAvatar;
    private void OnEditOwnAvatar(object sender, RoutedEventArgs args) => EditOwnAvatarRequested?.Invoke();
    private void OnSettingsClick(object sender, RoutedEventArgs args) => SettingsRequested?.Invoke();

    public PairedView()
    {
        InitializeComponent();
        if (!new UISettings().AnimationsEnabled) ClearButton.Transitions = null;
        PartnerAvatarHost.Children.Add(partnerAvatarEditor);
        partnerAvatarEditor.Clicked += () => EditProfileRequested?.Invoke();
        ComposerTextBox.TextCompositionStarted += (_, _) => composing = true;
        ComposerTextBox.TextCompositionEnded += (_, _) => composing = false;
        MessageRows.Children.Remove(ReceivedRow);
        MessageRows.Children.Remove(SentRow);
    }

    private void UpdateClearButtonVisibility()
    {
        var show = receivedPointerOver || ClearButton.FocusState != FocusState.Unfocused;
        ClearButton.Opacity = show ? 1 : 0;
        ClearButton.IsHitTestVisible = show;
    }

    private void OnReceivedPointerEntered(object sender, PointerRoutedEventArgs args)
    {
        receivedPointerOver = true;
        UpdateClearButtonVisibility();
    }

    private void OnReceivedPointerExited(object sender, PointerRoutedEventArgs args)
    {
        receivedPointerOver = false;
        UpdateClearButtonVisibility();
    }

    private void OnClearFocusChanged(object sender, RoutedEventArgs args) => UpdateClearButtonVisibility();

    public void Initialize(CoupleClient coupleClient, string path)
    {
        client = coupleClient;
        logPath = path;
        Update();
        MessageRows.ChildrenTransitions = new TransitionCollection
        {
            new AddDeleteThemeTransition(),
            new RepositionThemeTransition()
        };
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

        partnerAvatarEditor.Avatar = client.Profile.Avatar ?? "";
        MessageAvatar.Text = client.Profile.Avatar;
        var currentAvatar = client.Settings.Avatar;
        OwnMessageAvatar.Text = currentAvatar;
        PartnerNameText.Text = client.Profile.Name;
        PresenceText.Text = client.Online && client.PartnerOnline ? "Online" : "Away";
        var presenceBrush = new SolidColorBrush(!client.Online ? Microsoft.UI.Colors.Gray : client.PartnerOnline ? Microsoft.UI.Colors.ForestGreen : Microsoft.UI.Colors.Gray);
        PresenceDot.Fill = presenceBrush;
        RetentionText.Visibility = !client.Online || !client.PartnerOnline || client.LastSent?.Status == SendStatus.Held ? Visibility.Visible : Visibility.Collapsed;
        ClientErrorText.Text = client.Error == "update_needed" ? "" : Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var message = client.Received;
        SetRowVisible(ReceivedRow, true);
        if (message is null)
        {
            MessageText.Text = "No message yet";
            ReceivedHeader.Visibility = Visibility.Collapsed;
            MessageTimestampText.Visibility = Visibility.Collapsed;
            ClearButton.Visibility = Visibility.Collapsed;
            ClockIcon.Visibility = Visibility.Collapsed;
        }

        if (message is not null)
        {
            MessageText.Text = message.Text;
            ReceivedHeader.Visibility = Visibility.Visible;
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
            SetRowVisible(SentRow, true);
        }
        else if (sent is null)
        {
            SetRowVisible(SentRow, false);
        }
        else
        {
            var isFlightMessage = flightMessage is not null && sent.Text == flightMessage && sent.SentAt != flightPriorSentAt;
            if (isFlightMessage) flightMessage = null;
            SetRowVisible(SentRow, true);
            SentMessageText.Text = sent.Text;
            SentTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(sent.SentAt).ToLocalTime().ToString("MMM d, h:mm tt");
            SendingRing.IsActive = sent.Status == SendStatus.Sending;
            SendingRing.Visibility = SendingRing.IsActive ? Visibility.Visible : Visibility.Collapsed;
            SentStatusIcon.Visibility = SendingRing.IsActive ? Visibility.Collapsed : Visibility.Visible;
            SentStatusIcon.Icon = sent.Status switch { SendStatus.Sent => FluentIcons.Common.Icon.Checkmark, SendStatus.Error => FluentIcons.Common.Icon.ErrorCircle, _ => FluentIcons.Common.Icon.Warning };
            OutgoingStatusText.Text = sent.Status switch { SendStatus.Sending => "Sending", SendStatus.Sent => "Sent", SendStatus.Held => "Holding your message", _ => "Couldn't send" };
        }
        sentAt = provisionalFlight ? flightPriorSentAt : sent?.SentAt;
        UpdateComposerState();
    }

    private void OnComposerBeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs args)
    {
        args.Cancel = TextLimits.Count(args.NewText) > 150;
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
        if (args.Key != VirtualKey.Enter || composing)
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
        SetRowVisible(SentRow, true);
        SentMessageText.Text = message;
        SentTimestampText.Text = DateTimeOffset.Now.ToString("MMM d, h:mm tt");
        SendingRing.IsActive = true;
        SendingRing.Visibility = Visibility.Visible;
        SentStatusIcon.Visibility = Visibility.Collapsed;
        OutgoingStatusText.Text = "Sending";
        MainPanel.UpdateLayout();

        ConnectedAnimationService.GetForCurrentView()
            .PrepareToAnimate("send", ComposerTextBox)
            .TryStart(SentMessageText);
    }

    private void CancelSendFlight()
    {
        flightMessage = null;
        Update();
    }

    private void SetRowVisible(Grid row, bool visible)
    {
        var index = -1;
        for (var i = 0; i < MessageRows.Children.Count; i++)
            if (ReferenceEquals(MessageRows.Children[i], row)) { index = i; break; }

        if (visible && index < 0)
        {
            var insertionIndex = ReferenceEquals(row, ReceivedRow) || MessageRows.Children.Count == 0 ? 0 : MessageRows.Children.Count;
            MessageRows.Children.Insert(insertionIndex, row);
        }
        else if (!visible && index >= 0)
        {
            MessageRows.Children.RemoveAt(index);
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

