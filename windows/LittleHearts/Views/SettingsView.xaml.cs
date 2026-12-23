using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class SettingsView : UserControl
{
    private CoupleClient? client;
    private string? logPath;
    private string profile = "default";
    private bool updating;
    public event Action? BackRequested;
    public event Action? EditAvatarRequested;
    public UIElement AvatarAnimationElement => AvatarPreview.AnimationElement;

    public SettingsView()
    {
        InitializeComponent();
        AvatarPreview.Clicked += () => EditAvatarRequested?.Invoke();
        NameInput.Configure(NameField);
    }
    public void Initialize(CoupleClient value, string path, string profile) { client = value; logPath = path; this.profile = profile; }
    public void Update()
    {
        if (client is null) return;
        updating = true;
        ProfileHeading.Visibility = AvatarPreview.Visibility = NameField.Visibility = UnlinkCard.Visibility = client.State == ClientState.Paired ? Visibility.Visible : Visibility.Collapsed;
        AvatarPreview.Avatar = client.Settings.Avatar;
        if (NameField.FocusState == FocusState.Unfocused && NameField.Text != client.OwnName) NameField.Text = client.OwnName ?? "";
        VersionText.Text = typeof(SettingsView).Assembly.GetName().Version?.ToString(3) ?? "�";
        ThemeChoice.SelectedIndex = (int)client.Settings.Theme;
        ClearChoice.SelectedIndex = (int)client.Settings.AutoClear;
        BackgroundChoice.SelectedIndex = (int)client.Settings.Background;
        TaskbarSwitch.IsOn = client.Settings.ShowInTaskbar;
        LoginSwitch.IsOn = client.Settings.StartAtLogin;
        SupportId.Text = client.SupportId ?? "—";
        updating = false;
    }
    private void OnBack(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
    private async void OnOwnNameChanged(object sender, TextChangedEventArgs e)
    {
        if (updating || client is null) return;
        var value = NameField.Text;
        await Run(() => client.SetOwnNameAsync(string.IsNullOrWhiteSpace(value) ? null : value));
    }
    private async void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && client is not null && ThemeChoice.SelectedIndex >= 0)
            await Run(() => client.SetSettingsAsync(client.Settings with { Theme = (AppTheme)ThemeChoice.SelectedIndex }));
    }
    private async void OnClearChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && client is not null && ClearChoice.SelectedIndex >= 0)
            await Run(() => client.SetSettingsAsync(client.Settings with { AutoClear = (AutoClear)ClearChoice.SelectedIndex }));
    }
    private async void OnLoginChanged(object sender, RoutedEventArgs e)
    {
        if (updating || client is null) return;
        var enabled = LoginSwitch.IsOn;
        await Run(async () => { LoginRegistration.Apply(enabled, profile); await client.SetSettingsAsync(client.Settings with { StartAtLogin = enabled }); });
    }
    private async void OnBackgroundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && client is not null && BackgroundChoice.SelectedIndex >= 0)
            await Run(() => client.SetSettingsAsync(client.Settings with { Background = (AppBackground)BackgroundChoice.SelectedIndex }));
    }
    private async void OnTaskbarChanged(object sender, RoutedEventArgs e)
    {
        if (!updating && client is not null)
            await Run(() => client.SetSettingsAsync(client.Settings with { ShowInTaskbar = TaskbarSwitch.IsOn }));
    }
    private void OnCopySupportId(object sender, RoutedEventArgs e)
    {
        if (client?.SupportId is not { Length: > 0 } id) return;
        var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
        data.SetText(id);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
    }
    private void OnSendLog(object sender, RoutedEventArgs e) => Helpers.OpenLog(logPath);
    private async void OnUnlink(object sender, RoutedEventArgs e) => await ConfirmUnlinkAsync();
    public async Task ConfirmUnlinkAsync()
    {
        if (client is null || XamlRoot is null) return;
        var dialog = new ContentDialog { XamlRoot = XamlRoot, Title = "Unlink partner?", Content = "This can't be undone. You'll need to pair again.", PrimaryButtonText = "Cancel", SecondaryButtonText = "Unlink" };
        if (await dialog.ShowAsync() == ContentDialogResult.Secondary)
            await Run(client.UnlinkAsync);
    }
    private async Task Run(Func<Task> action)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        try { await action(); }
        catch (Exception) { ErrorText.Visibility = Visibility.Visible; Update(); }
    }
}
