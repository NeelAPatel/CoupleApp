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
    protected override UIElement BuildContent()
    {
        view = new AvatarPickerView(Services.AvatarDraft ?? Services.Client.Settings.Avatar);
        view.BackRequested += Services.GoBack;
        view.AvatarSelected += OnAvatarSelected;
        return view;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        view!.SetCurrentAvatar(Services.AvatarDraft ?? Services.Client.Settings.Avatar);
        Services.StartAvatarPickerAnimation(view!.AvatarAnimationElement);
    }

    private async void OnAvatarSelected(string avatar, UIElement source)
    {
        if (Services.Client.HasProfile)
        {
            try { await Services.Client.SetSettingsAsync(Services.Client.Settings with { Avatar = avatar }); }
            catch (Exception) { return; }
        }
        else Services.AvatarDraft = avatar;
        Services.ReturnFromAvatarPicker(source);
    }
}
