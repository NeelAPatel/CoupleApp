using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class ProfileSettingsPage : UserControl
{
    private readonly SettingsPageContext context;
    private bool updating;

    public ProfileSettingsPage(SettingsPageContext context)
    {
        InitializeComponent();
        this.context = context;
        AvatarPreview.Avatar = context.Client.Settings.Avatar;
        AvatarPreview.Clicked += context.OpenAvatarPicker;
        NameInput.Configure(NameField);
        Update();
    }

    public void Update()
    {
        updating = true;
        var paired = context.Client.State == LittleHearts.Core.ClientState.Paired;
        ProfileContent.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
        AvatarPreview.Avatar = context.Client.Settings.Avatar;
        if (NameField.FocusState == FocusState.Unfocused && NameField.Text != context.Client.OwnName)
            NameField.Text = context.Client.OwnName ?? "";
        updating = false;
    }

    public async Task ConfirmUnlinkAsync()
    {
        if (context.Client.State != LittleHearts.Core.ClientState.Paired || XamlRoot is null) return;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Unlink partner?",
            Content = "This can't be undone. You'll need to pair again.",
            PrimaryButtonText = "Cancel",
            SecondaryButtonText = "Unlink"
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Secondary)
            await Run(context.Client.UnlinkAsync);
    }

    private async void OnOwnNameChanged(object sender, TextChangedEventArgs e)
    {
        if (updating) return;
        var value = NameField.Text;
        await Run(() => context.Client.SetOwnNameAsync(string.IsNullOrWhiteSpace(value) ? null : value));
    }

    private async void OnUnlink(object sender, RoutedEventArgs e) => await ConfirmUnlinkAsync();

    private async Task Run(Func<Task> action)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        try { await action(); }
        catch (Exception)
        {
            ErrorText.Visibility = Visibility.Visible;
            Update();
        }
    }
}
