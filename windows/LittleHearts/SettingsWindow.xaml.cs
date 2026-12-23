using LittleHearts.Core;
using LittleHearts.Pages;
using LittleHearts.Views;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace LittleHearts;

public sealed partial class SettingsWindow : Window
{
    private readonly CoupleClient client;
    private readonly string logPath;
    private readonly string profile;
    private readonly AppWindow appWindow;
    private OwnSettingsProfileEditor? ownEditor;
    private ProfileView? partnerEditor;
    private UIElement? editorBeforeAvatarPicker;
    private SettingsEditor currentEditor;
    private AvatarPickerTarget avatarPickerTarget;
    private AppBackground? appliedBackground;
    private bool updating;

    private enum SettingsEditor { None, OwnProfile, PartnerProfile, AvatarPicker }

    public SettingsWindow(CoupleClient client, string logPath, string profile)
    {
        InitializeComponent();
        this.client = client;
        this.logPath = logPath;
        this.profile = profile;

        Title = "Settings";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));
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

        VersionText.Text = $"Version {typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3) ?? "—"}";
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

        if (client.State != ClientState.Paired || WindowRoot.XamlRoot is null) return;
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

        if (!paired && (currentEditor == SettingsEditor.PartnerProfile
            || currentEditor == SettingsEditor.AvatarPicker && avatarPickerTarget == AvatarPickerTarget.Partner))
            ShowSettingsPage();

        if (ownEditor is not null && currentEditor == SettingsEditor.OwnProfile)
            ownEditor.UpdateFromClient(client.OwnName, client.Settings.Avatar);
        if (partnerEditor is not null && (currentEditor == SettingsEditor.PartnerProfile
            || currentEditor == SettingsEditor.AvatarPicker && avatarPickerTarget == AvatarPickerTarget.Partner))
            partnerEditor.UpdateFromClient();
        if (currentEditor == SettingsEditor.AvatarPicker && EditorHost.Children.FirstOrDefault() is AvatarPickerView picker)
            picker.SetCurrentAvatar(avatarPickerTarget == AvatarPickerTarget.Own
                ? client.Settings.Avatar
                : client.Profile.Avatar ?? "");

        UpdateSettingsControls();
    }

    private void PartnerAvatarHeaderUpdate(bool paired)
    {
        if (!paired) return;
        PartnerProfileName.Text = client.Profile.Name;
        PartnerAvatar.Avatar = client.Profile.Avatar ?? "";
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
        updating = false;
    }

    private void ShowOwnProfileEditor()
    {
        ownEditor = new OwnSettingsProfileEditor(client.OwnName, client.Settings.Avatar);
        ownEditor.AvatarRequested += () => ShowAvatarPicker(AvatarPickerTarget.Own);
        ownEditor.NameChanged += OnOwnNameChanged;
        ShowEditor(ownEditor, "Your profile", SettingsEditor.OwnProfile);
    }

    private void ShowPartnerProfileEditor()
    {
        if (client.State != ClientState.Paired) return;
        partnerEditor = new ProfileView(client, client.Profile.Name, client.Profile.Avatar ?? "", client.PartnerAvatarOverride);
        partnerEditor.AvatarRequested += () => ShowAvatarPicker(AvatarPickerTarget.Partner);
        partnerEditor.BackRequested += ShowSettingsPage;
        partnerEditor.Saved += ShowSettingsPage;
        ShowEditor(partnerEditor, "Edit partner", SettingsEditor.PartnerProfile);
    }

    private void ShowEditor(UIElement editor, string title, SettingsEditor mode)
    {
        currentEditor = mode;
        AppTitleBar.Title = title;
        AppTitleBar.IsBackButtonVisible = true;
        SaveErrorInfoBar.IsOpen = false;
        EditorHost.Children.Clear();
        EditorHost.Children.Add(editor);
        EditorScroller.Visibility = Visibility.Visible;
        SettingsScroller.Visibility = Visibility.Collapsed;
    }

    private void ShowAvatarPicker(AvatarPickerTarget target)
    {
        if (target == AvatarPickerTarget.Partner && client.State != ClientState.Paired) return;
        avatarPickerTarget = target;
        editorBeforeAvatarPicker = EditorHost.Children.FirstOrDefault();
        var avatar = target == AvatarPickerTarget.Own
            ? client.Settings.Avatar
            : client.Profile.Avatar ?? "";
        var picker = new AvatarPickerView(avatar);
        picker.AvatarSelected += async selectedAvatar =>
        {
            if (target == AvatarPickerTarget.Partner)
            {
                partnerEditor?.SetAvatarOverride(selectedAvatar);
                ReturnToProfileEditor();
                return;
            }

            var saved = await RunAsync(() => client.SetSettingsAsync(client.Settings with { Avatar = selectedAvatar }));
            if (saved) ReturnToProfileEditor();
        };
        ShowEditor(picker, "Choose avatar", SettingsEditor.AvatarPicker);
    }

    private void ReturnToProfileEditor()
    {
        if (editorBeforeAvatarPicker is null)
        {
            ShowSettingsPage();
            return;
        }

        var mode = avatarPickerTarget == AvatarPickerTarget.Own
            ? SettingsEditor.OwnProfile
            : SettingsEditor.PartnerProfile;
        ShowEditor(editorBeforeAvatarPicker, mode == SettingsEditor.OwnProfile ? "Your profile" : "Edit partner", mode);
        editorBeforeAvatarPicker = null;
    }

    private void ShowSettingsPage()
    {
        currentEditor = SettingsEditor.None;
        editorBeforeAvatarPicker = null;
        EditorHost.Children.Clear();
        EditorScroller.Visibility = Visibility.Collapsed;
        SettingsScroller.Visibility = Visibility.Visible;
        AppTitleBar.Title = "Settings";
        AppTitleBar.IsBackButtonVisible = false;
        SaveErrorInfoBar.IsOpen = false;
    }

    private void OnBackRequested(TitleBar sender, object args)
    {
        if (currentEditor == SettingsEditor.AvatarPicker)
            ReturnToProfileEditor();
        else if (currentEditor != SettingsEditor.None)
            ShowSettingsPage();
    }

    private async void OnOwnNameChanged(string value)
    {
        var editor = ownEditor;
        if (editor is null) return;
        var saved = await RunAsync(() => client.SetOwnNameAsync(string.IsNullOrWhiteSpace(value) ? null : value));
        if (saved) editor.MarkNameSaved(value);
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
        if (updating) return;
        var enabled = LoginSwitch.IsOn;
        await RunAsync(async () =>
        {
            LoginRegistration.Apply(enabled, profile);
            await client.SetSettingsAsync(client.Settings with { StartAtLogin = enabled });
        });
    }

    private async void OnTaskbarChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await RunAsync(() => client.SetSettingsAsync(client.Settings with { ShowInTaskbar = TaskbarSwitch.IsOn }));
    }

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

    private void OnCopySupportId(object sender, RoutedEventArgs e)
    {
        if (client.SupportId is not { Length: > 0 } id) return;
        var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
        data.SetText(id);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
    }

    private void OnSendLog(object sender, RoutedEventArgs e) => Helpers.OpenLog(logPath);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
}
