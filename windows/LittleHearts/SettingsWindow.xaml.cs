using LittleHearts.Core;
using LittleHearts.Pages;
using LittleHearts.Views;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class SettingsWindow : Window
{
    private readonly CoupleClient client;
    private readonly NotificationService notifications;
    private readonly string logPath;
    private readonly string profile;
    private readonly AppWindow appWindow;
    private SettingsProfileEditor? profileEditor;
    private SettingsEditor currentEditor;
    private AppBackground? appliedBackground;
    private bool updating;
    private ClientState? lastState;
    private AppUpdates? appUpdates;
    private UpdateManifest? availableUpdate;

    private enum SettingsEditor
    {
        None, OwnProfile, PartnerProfile
    }

    public SettingsWindow(CoupleClient client, string logPath, string profile, NotificationService notifications)
    {
        InitializeComponent();
        this.client = client;
        this.notifications = notifications;
        this.logPath = logPath;
        this.profile = profile;

        Title = "Settings";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppTitleBar.IconSource = new ImageIconSource
        {
            ImageSource = new BitmapImage(new Uri(System.IO.Path.Combine(AppContext.BaseDirectory, "windows.ico")))
        };

        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));
        appWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "windows.ico"));
        appWindow.IsShownInSwitchers = true;
        var hwnd = WindowNative.GetWindowHandle(this);
        var dpi = GetDpiForWindow(hwnd);
        var scale = (dpi == 0 ? 96 : dpi) / 96.0;
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.PreferredMinimumWidth = (int)Math.Ceiling(480 * scale);
            presenter.PreferredMinimumHeight = (int)Math.Ceiling(560 * scale);
        }

        var workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min(workArea.Width, (int)Math.Ceiling(560 * scale));
        var height = Math.Min(workArea.Height, (int)Math.Ceiling(760 * scale));
        var x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
        var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));

        OwnAvatar.Clicked += ShowOwnProfileEditor;
        PartnerAvatar.Clicked += ShowPartnerProfileEditor;
        client.Changed += OnClientChanged;
        Closed += (_, _) => client.Changed -= OnClientChanged;
        Activated += (_, _) => UpdateSettingsControls();

        VersionText.Text = typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3) ?? "—";
        UpdateFromClient();
    }

    public async Task ConfirmUnlinkAsync()
    {
        if (!WindowRoot.IsLoaded)
        {
            var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            RoutedEventHandler? handler = null;
            handler = (_, _) =>
            {
                WindowRoot.Loaded -= handler;
                loaded.TrySetResult();
            };
            WindowRoot.Loaded += handler;
            await loaded.Task;
        }

        if (client.State != ClientState.Paired || WindowRoot.XamlRoot is null)
            return;
        var dialog = new ContentDialog
        {
            XamlRoot = WindowRoot.XamlRoot,
            Title = "Unlink partner?",
            Content = "This can't be undone. You'll need to pair again.",
            PrimaryButtonText = "Unlink",
            SecondaryButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Secondary
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            await RunAsync(client.UnlinkAsync);
    }

    private void OnClientChanged() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, UpdateFromClient);

    private void UpdateFromClient()
    {
        WindowRoot.RequestedTheme = client.Settings.Theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        if (appliedBackground != client.Settings.Background)
        {
            appliedBackground = client.Settings.Background;
            SystemBackdrop = appliedBackground == AppBackground.Acrylic
                ? new DesktopAcrylicBackdrop()
                : new MicaBackdrop();
        }

        var paired = client.State == ClientState.Paired;
        OwnAvatar.Avatar = client.Settings.Avatar;
        OwnProfileName.Text = string.IsNullOrWhiteSpace(client.OwnName) ? "Add your name" : client.OwnName;
        PartnerAvatarHeaderUpdate(paired);
        PartnerSection.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
        RelationshipMark.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
        PartnerProfileHeader.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
        SupportId.Text = client.SupportId ?? "—";

        // Any unlink or pairing reset drops an open editor, so its draft cannot be saved back.
        var reset = client.State != lastState && client.State is ClientState.Unpaired or ClientState.UnlinkPending;
        if (!paired && (reset || currentEditor == SettingsEditor.PartnerProfile))
            ShowSettingsPage();

        lastState = client.State;

        if (profileEditor is not null && currentEditor != SettingsEditor.None)
            profileEditor.UpdateFromClient();

        UpdateSettingsControls();
    }

    private void PartnerAvatarHeaderUpdate(bool paired)
    {
        if (!paired)
        {
            PartnerProfileName.Text = "";
            PartnerAvatar.Avatar = "";
            return;
        }
        PartnerProfileName.Text = client.Profile.Name;
        PartnerAvatar.Avatar = client.PartnerAvatarOverride ?? client.Profile.Avatar ?? "";
    }

    private void UpdateSettingsControls()
    {
        updating = true;
        AnimationChoice.SelectedIndex = (int)client.Settings.SendAnimation;
        AnimationSourceChoice.SelectedIndex = client.Settings.SendAnimationSource == SendAnimationSource.MessageBox ? 0 : 1;
        ClearChoice.SelectedIndex = (int)client.Settings.AutoClear;
        ThemeChoice.SelectedIndex = (int)client.Settings.Theme;
        BackgroundChoice.SelectedIndex = (int)client.Settings.Background;
        LoginSwitch.IsOn = client.Settings.StartAtLogin;
        TaskbarSwitch.IsOn = client.Settings.ShowInTaskbar;
        NotificationsSwitch.IsOn = client.Settings.Notifications;
        TestNotificationButton.IsEnabled = client.Settings.Notifications;
        HideMessageSwitch.IsOn = client.Settings.HideMessage;
        HideNameSwitch.IsOn = client.Settings.HidePartnerName;
        NotificationsCard.Description = notifications.IsWindowsDisabled() ? "Notifications are turned off in Windows" : "Show popups for new messages";
        updating = false;
    }

    private void ShowOwnProfileEditor()
    {
        profileEditor = new SettingsProfileEditor(client, isPartner: false);
        ShowEditor(profileEditor, "Your profile", SettingsEditor.OwnProfile);
    }

    private void ShowPartnerProfileEditor()
    {
        if (client.State != ClientState.Paired)
            return;
        profileEditor = new SettingsProfileEditor(client, isPartner: true);
        ShowEditor(profileEditor, "Edit partner", SettingsEditor.PartnerProfile);
    }

    private void ShowEditor(UIElement editor, string title, SettingsEditor mode)
    {
        currentEditor = mode;
        if (editor is SettingsProfileEditor profile)
            profile.NameField.TextChanged += (_, _) => UpdateEditorSave();
        UpdateEditorSave();
        AppTitleBar.Title = title;
        AppTitleBar.IsBackButtonVisible = true;
        SaveErrorInfoBar.IsOpen = false;
        EditorHost.Children.Clear();
        EditorHost.Children.Add(editor);
        EditorLayout.Visibility = Visibility.Visible;
        SettingsScroller.Visibility = Visibility.Collapsed;
    }

    private void UpdateEditorSave() => EditorSaveButton.IsEnabled = currentEditor != SettingsEditor.OwnProfile ||
        (profileEditor is not null && !string.IsNullOrWhiteSpace(profileEditor.NameField.Text));

    private void ShowSettingsPage()
    {
        currentEditor = SettingsEditor.None;
        profileEditor = null;
        EditorHost.Children.Clear();
        EditorLayout.Visibility = Visibility.Collapsed;
        SettingsScroller.Visibility = Visibility.Visible;
        AppTitleBar.Title = "Settings";
        AppTitleBar.IsBackButtonVisible = false;
        SaveErrorInfoBar.IsOpen = false;
    }

    private void OnBackRequested(TitleBar sender, object args)
    {
        if (currentEditor != SettingsEditor.None)
            ShowSettingsPage();
    }

    private void OnEditorCancel(object sender, RoutedEventArgs e) => ShowSettingsPage();

    private async void OnEditorSave(object sender, RoutedEventArgs e)
    {
        var editor = profileEditor;
        if (editor is null)
            return;
        var saved = await RunAsync(async () =>
        {
            if (currentEditor == SettingsEditor.PartnerProfile)
            {
                if (editor.ResetToTheirProfile)
                    await client.ResetPartnerProfileAsync();
                else
                    await client.SetProfileAsync(new PartnerProfile(editor.UseTheirName ? "" : editor.NameField.Text, editor.PartnerAvatarOverride));
            }
            else
            {
                await client.CompleteAboutYouAsync(editor.NameField.Text, editor.Avatar);
            }
        });
        if (saved)
            ShowSettingsPage();
    }

    private async void OnAnimationChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && AnimationChoice.SelectedIndex >= 0)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { SendAnimation = (SendAnimationType)AnimationChoice.SelectedIndex }));
    }

    private async void OnAnimationSourceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && AnimationSourceChoice.SelectedIndex >= 0)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { SendAnimationSource = AnimationSourceChoice.SelectedIndex == 0 ? SendAnimationSource.MessageBox : SendAnimationSource.TypedText }));
    }

    private async void OnClearChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && ClearChoice.SelectedIndex >= 0)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { AutoClear = (AutoClear)ClearChoice.SelectedIndex }));
    }

    private async void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && ThemeChoice.SelectedIndex >= 0)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { Theme = (AppTheme)ThemeChoice.SelectedIndex }));
    }

    private async void OnBackgroundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && BackgroundChoice.SelectedIndex >= 0)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { Background = (AppBackground)BackgroundChoice.SelectedIndex }));
    }

    private async void OnLoginChanged(object sender, RoutedEventArgs e)
    {
        if (updating)
            return;
        var enabled = LoginSwitch.IsOn;
        await RunAsync(async () =>
        {
            LoginRegistration.Apply(enabled, profile);
            await client.SetSettingsAsync(client.Settings with
            {
                StartAtLogin = enabled
            });
        });
    }

    private async void OnTaskbarChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { ShowInTaskbar = TaskbarSwitch.IsOn }));
    }

    private async void OnNotificationsChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { Notifications = NotificationsSwitch.IsOn }));
    }

    private async void OnHideMessageChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { HideMessage = HideMessageSwitch.IsOn }));
    }

    private async void OnHideNameChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { HidePartnerName = HideNameSwitch.IsOn }));
    }

    private async void OnOpenNotificationSettings(object sender, RoutedEventArgs e)
    {
        try
        {
            await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:notifications"));
        }
        catch (Exception ex) { notifications.LogFailure(ex); }
    }

    private void OnTestNotification(object sender, RoutedEventArgs e) => notifications.ShowTest();

    private async void OnUnlink(object sender, RoutedEventArgs e) => await ConfirmUnlinkAsync();

    private async Task<bool> RunAsync(Func<Task> action)
    {
        SaveErrorInfoBar.IsOpen = false;
        try
        {
            await action();
            return true;
        }
        catch (Exception)
        {
            SaveErrorInfoBar.IsOpen = true;
            UpdateSettingsControls();
            return false;
        }
    }

    private void OnCopyPairingId(object sender, RoutedEventArgs e)
    {
        if (client.SupportId is not { Length: > 0 } id)
            return;
        var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
        data.SetText(id);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
    }

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        OpenUpdatesButton.Visibility = Visibility.Collapsed;
        InstallUpdateButton.Visibility = Visibility.Collapsed;
        InstallUpdateButton.IsEnabled = true;
        availableUpdate = null;
        UpdateStatus.Text = "Checking...";
        try
        {
            appUpdates = AppUpdates.Create(logPath);
            if (appUpdates is not null)
            {
                availableUpdate = await appUpdates.CheckAsync();
                UpdateStatus.Text = availableUpdate is null ? "Up to date" : "Update available";
                InstallUpdateButton.Visibility = availableUpdate is null ? Visibility.Collapsed : Visibility.Visible;
                return;
            }
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("LittleHearts");
            using var response = await http.GetAsync("https://api.github.com/repos/NeelAPatel/LittleHearts/releases/latest");
            response.EnsureSuccessStatusCode();
            using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var tag = json.RootElement.GetProperty("tag_name").GetString();
            var newer = ReleaseVersion.IsNewer(tag, typeof(SettingsWindow).Assembly.GetName().Version!);
            UpdateStatus.Text = newer ? "Update available" : "Up to date";
            OpenUpdatesButton.Visibility = newer ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception)
        {
            UpdateStatus.Text = "Couldn't check for updates";
            if (appUpdates is null)
                OpenUpdatesButton.Visibility = Visibility.Visible;
        }
        finally { CheckUpdatesButton.IsEnabled = true; }
    }

    private async void OnInstallUpdate(object sender, RoutedEventArgs e)
    {
        if (appUpdates is null || availableUpdate is null)
            return;
        InstallUpdateButton.IsEnabled = false;
        CheckUpdatesButton.IsEnabled = false;
        UpdateStatus.Text = "Installing...";
        try
        {
            await appUpdates.InstallAsync(availableUpdate);
            UpdateStatus.Text = "Installing update";
        }
        catch (Exception) { UpdateStatus.Text = "Couldn't install update"; InstallUpdateButton.IsEnabled = true; }
        finally { CheckUpdatesButton.IsEnabled = true; }
    }

    private async void OnOpenUpdates(object sender, RoutedEventArgs e)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri("https://github.com/NeelAPatel/LittleHearts/releases/latest"));
    }

    private void OnSendLog(object sender, RoutedEventArgs e) => Helpers.OpenLog(logPath);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
}
