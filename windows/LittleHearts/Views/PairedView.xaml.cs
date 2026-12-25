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
    private bool preservingSentRow;
    private int composerRevision;
    private Storyboard? composerEntrance;
    private int composerEntranceRevision;
    private bool composing;
    private bool receivedPointerOver;
    private string? flightMessage;
    private long? flightPriorSentAt;
    public event Action? SettingsRequested;
    private void OnSettingsClick(object sender, RoutedEventArgs args) => SettingsRequested?.Invoke();

    public PairedView()
    {
        InitializeComponent();
        if (!new UISettings().AnimationsEnabled)
            ClearButton.Transitions = null;
        ComposerTextBox.TextCompositionStarted += (_, _) => composing = true;
        ComposerTextBox.TextCompositionEnded += (_, _) => composing = false;
        MessageRows.Children.Remove(ReceivedRow);
        MessageRows.Children.Remove(SentRow);
    }

    public bool FocusComposer() => ComposerTextBox.Focus(FocusState.Programmatic);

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

        PartnerAvatar.Avatar = client.Profile.Avatar;
        MessageAvatar.Avatar = client.Profile.Avatar;
        var currentAvatar = client.Settings.Avatar;
        OwnMessageAvatar.Avatar = currentAvatar;
        PartnerNameText.Text = client.Profile.Name;
        PresenceText.Text = client.Online && client.PartnerOnline ? "Online" : "Away";
        var presenceBrush = new SolidColorBrush(!client.Online ? Microsoft.UI.Colors.Gray : client.PartnerOnline ? Microsoft.UI.Colors.ForestGreen : Microsoft.UI.Colors.Gray);
        PresenceDot.Fill = presenceBrush;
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
        var provisionalFlight = preservingSentRow || (flightMessage is not null && (sent is null || sent.SentAt == flightPriorSentAt));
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
            if (isFlightMessage)
                flightMessage = null;
            SetRowVisible(SentRow, true);
            SentMessageText.Text = sent.Text;
            SentTimestampText.Text = DateTimeOffset.FromUnixTimeMilliseconds(sent.SentAt).ToLocalTime().ToString("MMM d, h:mm tt");
            SendingRing.IsActive = sent.Status == SendStatus.Sending;
            SendingRing.Visibility = SendingRing.IsActive ? Visibility.Visible : Visibility.Collapsed;
            SentStatusIcon.Visibility = SendingRing.IsActive ? Visibility.Collapsed : Visibility.Visible;
            SentStatusIcon.Icon = sent.Status switch
            {
                SendStatus.Sent => FluentIcons.Common.Icon.Checkmark,
                SendStatus.Error => FluentIcons.Common.Icon.ErrorCircle,
                _ => FluentIcons.Common.Icon.Warning
            };
            OutgoingStatusText.Text = sent.Status switch
            {
                SendStatus.Sending => "Sending",
                SendStatus.Sent => "Sent",
                SendStatus.Held => "Holding your message",
                _ => "Couldn't send"
            };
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
        composerRevision++;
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
            await AnimateSendAsync(message, originalText, composerRevision);
            await client.SendMessageAsync(message);
        }
        catch (Exception)
        {
            CancelSendFlight();
            if (string.IsNullOrEmpty(ComposerTextBox.Text))
                ComposerTextBox.Text = originalText;
            ActionErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            sending = false;
            UpdateComposerState();
        }
    }

    private async Task AnimateSendAsync(string message, string originalText, int revision)
    {
        var settings = client!.Settings;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var started = false;
        ConnectedAnimation? animation = null;
        var enabled = new UISettings().AnimationsEnabled;
        var transitions = MessageRows.ChildrenTransitions;
        FrameworkElement? destination = null;
        var entranceStarted = false;
        var previousBubble = MessageRows.Children.Contains(SentRow) && sentAt is not null;
        Storyboard? bubbleExit = null;
        composerEntrance?.Stop();
        composerEntrance = null;
        composerEntranceRevision++;
        ComposerTextBox.Opacity = 1;
        ComposerTextBox.RenderTransform = null;
        try
        {
            if (enabled)
            {
                if (previousBubble)
                {
                    preservingSentRow = true;
                    bubbleExit = await PlayThemeAnimationAsync(SentBubble, new PopOutThemeAnimation());
                }
                FrameworkElement source = ComposerTextBox;
                if (settings.SendAnimationSource == SendAnimationSource.TypedText)
                {
                    ComposerOverlay.Text = originalText;
                    ComposerOverlay.FontFamily = ComposerTextBox.FontFamily;
                    ComposerOverlay.FontSize = ComposerTextBox.FontSize;
                    ComposerOverlay.Foreground = ComposerTextBox.Foreground;
                    var padding = ComposerTextBox.Padding;
                    var border = ComposerTextBox.BorderThickness;
                    ComposerOverlay.Margin = new Thickness(padding.Left + border.Left, padding.Top + border.Top, padding.Right + border.Right, padding.Bottom + border.Bottom);
                    ComposerOverlay.Visibility = Visibility.Visible;
                    ComposerOverlay.UpdateLayout();
                    await NextFrameAsync();
                    source = ComposerOverlay;
                }
                var service = ConnectedAnimationService.GetForCurrentView();
                animation = service.PrepareToAnimate("send", source);
                animation.Configuration = settings.SendAnimation switch
                {
                    SendAnimationType.Gravity => new GravityConnectedAnimationConfiguration(),
                    SendAnimationType.Basic => new BasicConnectedAnimationConfiguration(),
                    _ => new DirectConnectedAnimationConfiguration()
                };
                destination = settings.SendAnimationSource == SendAnimationSource.TypedText ? SentMessageText : SentBubble;
                destination.Opacity = 0;
                MessageRows.ChildrenTransitions = null;
                if (settings.SendAnimationSource == SendAnimationSource.MessageBox)
                {
                    ComposerTextBox.Opacity = 0;
                    var slide = new TranslateTransform { Y = Math.Max(ComposerTextBox.ActualHeight, 48) };
                    ComposerTextBox.RenderTransform = slide;
                    var direct = settings.SendAnimation == SendAnimationType.Direct;
                    var duration = TimeSpan.FromMilliseconds(direct ? 200 : 300);
                    var spline = direct ? new KeySpline { ControlPoint1 = new Windows.Foundation.Point(0.1, 0.9), ControlPoint2 = new Windows.Foundation.Point(0.2, 1.0) }
                        : new KeySpline { ControlPoint1 = new Windows.Foundation.Point(0.8, 0.0), ControlPoint2 = new Windows.Foundation.Point(0.2, 1.0) };
                    var fadeSpline = direct ? new KeySpline { ControlPoint1 = new Windows.Foundation.Point(0.1, 0.9), ControlPoint2 = new Windows.Foundation.Point(0.2, 1.0) }
                        : new KeySpline { ControlPoint1 = new Windows.Foundation.Point(0.8, 0.0), ControlPoint2 = new Windows.Foundation.Point(0.2, 1.0) };
                    var slideAnimation = new DoubleAnimationUsingKeyFrames();
                    slideAnimation.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = slide.Y });
                    slideAnimation.KeyFrames.Add(new SplineDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(duration), Value = 0, KeySpline = spline });
                    Storyboard.SetTarget(slideAnimation, slide);
                    Storyboard.SetTargetProperty(slideAnimation, "Y");
                    var fadeAnimation = new DoubleAnimationUsingKeyFrames();
                    fadeAnimation.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 0 });
                    fadeAnimation.KeyFrames.Add(new SplineDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(duration), Value = 1, KeySpline = fadeSpline });
                    Storyboard.SetTarget(fadeAnimation, ComposerTextBox);
                    Storyboard.SetTargetProperty(fadeAnimation, "Opacity");
                    composerEntrance = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(50) };
                    composerEntrance.Children.Add(slideAnimation);
                    composerEntrance.Children.Add(fadeAnimation);
                }
            }
            preservingSentRow = false;
            bubbleExit?.Stop();
            StartSendFlight(message);
            UpdateLayout();
            if (animation is not null)
            {
                var completed = new TaskCompletionSource();
                animation.Completed += (_, _) => completed.TrySetResult();
                started = animation.TryStart(destination!);
                destination!.Opacity = 1;
                ComposerOverlay.Visibility = Visibility.Collapsed;
                if (composerRevision == revision)
                    ComposerTextBox.Text = string.Empty;
                if (started)
                {
                    _ = LogAnimationOnCompletionAsync(completed.Task, settings, watch);
                    if (composerEntrance is not null)
                    {
                        entranceStarted = true;
                        _ = RunComposerEntranceAsync(composerEntrance, composerEntranceRevision);
                    }
                }
            }
            if (!enabled && composerRevision == revision)
                ComposerTextBox.Text = string.Empty;
            if (!started)
                LogAnimation(settings, false, watch.ElapsedMilliseconds);
        }
        finally
        {
            preservingSentRow = false;
            ComposerOverlay.Visibility = Visibility.Collapsed;
            if (!entranceStarted)
            {
                composerEntrance?.Stop();
                composerEntrance = null;
                ComposerTextBox.Opacity = 1;
                ComposerTextBox.RenderTransform = null;
            }
            if (destination is not null)
                destination.Opacity = 1;
            bubbleExit?.Stop();
            SentBubble.Opacity = 1;
            MessageRows.ChildrenTransitions = transitions;
        }
    }

    private async Task RunComposerEntranceAsync(Storyboard entrance, int revision)
    {
        try
        {
            if (revision != composerEntranceRevision || !ReferenceEquals(composerEntrance, entrance))
                return;

            var entranceCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            entrance.Completed += (_, _) => entranceCompleted.TrySetResult();
            entrance.Begin();
            await Task.WhenAny(entranceCompleted.Task, Task.Delay(1000));
        }
        finally
        {
            if (revision == composerEntranceRevision && ReferenceEquals(composerEntrance, entrance))
            {
                entrance.Stop();
                composerEntrance = null;
                ComposerTextBox.Opacity = 1;
                ComposerTextBox.RenderTransform = null;
            }
        }
    }

    private static Storyboard CreateThemeStoryboard(FrameworkElement target, params Timeline[] animations)
    {
        var storyboard = new Storyboard();
        foreach (var animation in animations)
        {
            Storyboard.SetTarget(animation, target);
            storyboard.Children.Add(animation);
        }
        return storyboard;
    }

    private static async Task<Storyboard> PlayThemeAnimationAsync(FrameworkElement target, params Timeline[] animations)
    {
        var storyboard = CreateThemeStoryboard(target, animations);
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        storyboard.Completed += (_, _) => completed.TrySetResult();
        storyboard.Begin();
        await Task.WhenAny(completed.Task, Task.Delay(150));
        return storyboard; // still holding its end state; the caller stops it after swapping the content
    }

    private static async Task NextFrameAsync()
    {
        var frame = new TaskCompletionSource();
        EventHandler<object>? handler = null;
        handler = (_, _) => frame.TrySetResult();
        CompositionTarget.Rendering += handler;
        try
        {
            await Task.WhenAny(frame.Task, Task.Delay(250));
        }
        finally { CompositionTarget.Rendering -= handler; }
    }

    private async Task LogAnimationOnCompletionAsync(Task completed, AppSettings settings, System.Diagnostics.Stopwatch watch)
    {
        await Task.WhenAny(completed, Task.Delay(2000));
        LogAnimation(settings, true, watch.ElapsedMilliseconds);
    }

    private void LogAnimation(AppSettings settings, bool started, long elapsed)
    {
        if (logPath is not null)
            new NonBlockingClientLogger(new RotatingFileClientLogger(logPath)).Write(new(DateTimeOffset.UtcNow, ClientLogEvent.SendAnimation, $"{settings.SendAnimation} {settings.SendAnimationSource} {started} {elapsed}"));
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
            if (ReferenceEquals(MessageRows.Children[i], row))
            {
                index = i;
                break;
            }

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

