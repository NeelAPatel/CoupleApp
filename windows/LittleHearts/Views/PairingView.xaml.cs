using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace LittleHearts.Views;

public sealed partial class PairingView : UserControl
{
    private CoupleClient? client;
    private readonly DispatcherTimer expiryTimer;
    private readonly IconFeedback copyFeedback;
    private readonly IconFeedback refreshFeedback;
    private bool refreshPending;
    private readonly ButtonActivationTrace refreshActivation;
    private Storyboard? refreshSpin;
    private int refreshRequestVersion;
    private string? codeBeforeRefresh;
    private long feedbackSequence;
    private int resetVersion;

    public PairingView()
    {
        InitializeComponent();
        refreshActivation = new(NewCodeButton);
        copyFeedback = new(CopyCodeButton, CopyIcon, CopyCheck, "Copy code", "Copied", UpdateCaption);
        refreshFeedback = new(NewCodeButton, RefreshIcon, null, "Refresh code", "Code refreshed", UpdateCaption);
        expiryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        expiryTimer.Tick += (_, _) => UpdateExpiry();
        Loaded += (_, _) => expiryTimer.Start();
        Unloaded += (_, _) => { expiryTimer.Stop(); ResetFeedback(); };
    }

    public void Initialize(CoupleClient coupleClient)
    {
        client = coupleClient;
        Update();
    }

    public void Update()
    {
        if (client is null)
            return;
        ClientErrorText.Text = Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text) ? Visibility.Collapsed : Visibility.Visible;
        PairingCodeText.Text = Helpers.FormatCode(client.Code);
        UpdateExpiry();
        NewCodeButton.IsEnabled = client.Online;

        if (refreshPending)
        {
            if (!string.IsNullOrEmpty(client.Error))
                refreshPending = false;
            else if (client.Code is not null && client.Code != codeBeforeRefresh)
            {
                refreshPending = false;
                ShowFeedback(refreshFeedback);
            }
        }
    }

    private void UpdateExpiry()
    {
        if (client?.ExpiresAt is long expiry)
        {
            var seconds = Math.Max(0, (int)Math.Ceiling((DateTimeOffset.FromUnixTimeMilliseconds(expiry) - DateTimeOffset.UtcNow).TotalSeconds));
            ExpiryText.Text = $"Expires in {seconds / 60}:{seconds % 60:00}";
        }
        else
            ExpiryText.Text = "Creating your code…";
    }

    private void OnCopyClick(object sender, RoutedEventArgs args)
    {
        if (string.IsNullOrEmpty(client?.Code))
            return;
        try
        {
            var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
            data.SetText(client.Code);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
            ShowFeedback(copyFeedback);
        }
        catch (Exception) { ActionErrorText.Visibility = Visibility.Visible; }
    }

    private async void OnNewCodeClick(object sender, RoutedEventArgs args)
    {
        client?.LogCreateClick(nameof(OnNewCodeClick), NewCodeButton.FocusState.ToString(), refreshActivation.Consume());
        ActionErrorText.Visibility = Visibility.Collapsed;
        refreshPending = true;
        codeBeforeRefresh = client!.Code;
        var version = resetVersion;
        var requestVersion = ++refreshRequestVersion;
        StartRefreshSpin();
        try
        {
            await client!.CreateAsync();
            if (version == resetVersion)
                Update();
        }
        catch (Exception)
        {
            if (version != resetVersion || requestVersion != refreshRequestVersion)
                return;
            refreshPending = false;
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }

    private void StartRefreshSpin()
    {
        if (refreshSpin is not null || !new UISettings().AnimationsEnabled)
            return;
        var storyboard = new Storyboard();
        // Eased per turn: Completed restarts it, so every turn speeds up and settles.
        var turn = new DoubleAnimationUsingKeyFrames();
        turn.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.85)),
            Value = 360,
            KeySpline = new KeySpline { ControlPoint1 = new(0.8, 0), ControlPoint2 = new(0.2, 1) }
        });
        Storyboard.SetTarget(turn, RefreshIcon.RenderTransform);
        Storyboard.SetTargetProperty(turn, "Angle");
        storyboard.Children.Add(turn);
        refreshSpin = storyboard;
        storyboard.Completed += (_, _) =>
        {
            if (refreshSpin != storyboard)
                return;
            if (refreshPending)
                storyboard.Begin();
            else
            {
                storyboard.Stop();
                refreshSpin = null;
            }
        };
        storyboard.Begin();
    }

    private async void OnCancelClick(object sender, RoutedEventArgs args)
    {
        ResetFeedback();
        ActionErrorText.Visibility = Visibility.Collapsed;
        try
        {
            await client!.CancelAsync();
        }
        catch (Exception) { ActionErrorText.Visibility = Visibility.Visible; }
    }

    private void ShowFeedback(IconFeedback feedback)
    {
        feedback.Show(++feedbackSequence);
        UpdateCaption();
        FrameworkElementAutomationPeer.CreatePeerForElement(FeedbackText)?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent,
            feedback.Message, "PairingFeedback");
    }

    private void UpdateCaption()
    {
        var latest = copyFeedback.Sequence > refreshFeedback.Sequence ? copyFeedback : refreshFeedback;
        FeedbackText.Text = latest.Sequence == 0 ? "" : latest.Message;
    }

    private void ResetFeedback()
    {
        resetVersion++;
        refreshPending = false;
        refreshSpin?.Stop();
        refreshSpin = null;
        copyFeedback.Reset();
        refreshFeedback.Reset();
        UpdateCaption();
    }

    private sealed class IconFeedback
    {
        private readonly Button button;
        private readonly FrameworkElement normal;
        private readonly FrameworkElement? check;
        private readonly string normalName;
        private readonly Action changed;
        private readonly DispatcherTimer timer = new();
        private Storyboard? animation;
        public string Message
        {
            get;
        }
        public long Sequence
        {
            get; private set;
        }

        public IconFeedback(Button button, FrameworkElement normal, FrameworkElement? check, string normalName, string message, Action changed)
        {
            this.button = button;
            this.normal = normal;
            this.check = check;
            // The Copy checkmark leaves sooner than the "Code refreshed" text.
            timer.Interval = TimeSpan.FromSeconds(check is null ? 1.5 : 1);
            this.normalName = normalName;
            Message = message;
            this.changed = changed;
            timer.Tick += (_, _) => { timer.Stop(); Sequence = 0; SetName(normalName); Swap(false); changed(); };
        }

        public void Show(long sequence)
        {
            bool alreadyShowing = Sequence != 0;
            Sequence = sequence;
            SetName(Message);
            if (!alreadyShowing)
                Swap(true);
            timer.Stop();
            timer.Start();
        }

        public void Reset()
        {
            timer.Stop();
            Sequence = 0;
            SetName(normalName);
            animation?.Stop();
            animation = null;
            SetVisuals(false);
        }

        private void SetName(string name)
        {
            ToolTipService.SetToolTip(button, name);
            AutomationProperties.SetName(button, name);
        }

        private void SetVisuals(bool showingCheck)
        {
            if (check is null)
                return;
            normal.Opacity = showingCheck ? 0 : 1;
            check.Opacity = showingCheck ? 1 : 0;
            ((ScaleTransform)normal.RenderTransform).ScaleX = ((ScaleTransform)normal.RenderTransform).ScaleY = 1;
            ((ScaleTransform)check.RenderTransform).ScaleX = ((ScaleTransform)check.RenderTransform).ScaleY = 1;
        }

        private void Swap(bool showingCheck)
        {
            if (check is null)
                return;
            animation?.Stop();
            animation = null;
            if (!new UISettings().AnimationsEnabled)
            {
                SetVisuals(showingCheck);
                return;
            }
            var outgoing = showingCheck ? normal : check;
            var incoming = showingCheck ? check : normal;
            SetVisuals(showingCheck);
            var storyboard = new Storyboard { FillBehavior = FillBehavior.Stop };
            AddAnimation(storyboard, outgoing, "Opacity", 1, 0);
            AddAnimation(storyboard, incoming, "Opacity", 0, 1);
            foreach (var property in new[] { "ScaleX", "ScaleY" })
            {
                AddAnimation(storyboard, outgoing.RenderTransform, property, 1, 0.5);
                AddAnimation(storyboard, incoming.RenderTransform, property, 0.5, 1);
            }
            animation = storyboard;
            storyboard.Completed += (_, _) => { if (animation == storyboard) animation = null; };
            storyboard.Begin();
        }

        private static void AddAnimation(Storyboard storyboard, DependencyObject target, string property, double from, double to)
        {
            var animation = new DoubleAnimation
            {
                From = from,
                To = to, // Fluent's ControlFastAnimationDuration.
                Duration = new Duration(TimeSpan.FromMilliseconds(167)),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            storyboard.Children.Add(animation);
        }
    }
}
