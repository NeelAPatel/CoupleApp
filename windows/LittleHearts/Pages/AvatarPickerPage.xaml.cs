using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class AvatarPickerPage : PanelPage
{
    public AvatarPickerPage() => InitializeComponent();

    private AvatarPickerView? view;
    public override PanelPageRoute Route => PanelPageRoute.AvatarPicker;
    public override bool HasBackButton => true;
    protected override UIElement BuildContent()
    {
        view = new AvatarPickerView(Services.AvatarDraft ?? CurrentAvatar());
        view.AvatarSelected += OnAvatarSelected;
        return view;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        view!.SetCurrentAvatar(Services.AvatarDraft ?? CurrentAvatar());
    }

    private async void OnAvatarSelected(string avatar)
    {
        if (Services.AvatarTarget == AvatarPickerTarget.Own && Services.Client.AboutYouCompleted)
        {
            try { await Services.Client.SetSettingsAsync(Services.Client.Settings with { Avatar = avatar }); }
            catch (Exception) { return; }
        }
        else Services.AvatarDraft = avatar;
        Services.GoBack();
    }

    private string CurrentAvatar() => Services.AvatarTarget == AvatarPickerTarget.Own
        ? Services.Client.Settings.Avatar
        : Services.Client.Profile.Avatar ?? "";
}
