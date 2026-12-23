using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class PairedPage : PanelPage
{
    public PairedPage() => InitializeComponent();

    private PairedView? view;
    public override PanelPageRoute Route => PanelPageRoute.Paired;
    protected override UIElement BuildContent()
    {
        view = new PairedView();
        view.Initialize(Services.Client, Services.LogPath);
        view.SettingsRequested += () => Services.NavigateToSettings();
        view.EditProfileRequested += () =>
        {
            Services.NameDraft = Services.Client.Profile.Name;
            Services.AvatarDraft = null;
            Services.Navigate(PanelPageRoute.EditPartner, drillIn: true);
        };
        view.EditOwnAvatarRequested += () =>
        {
            Services.AvatarDraft = Services.Client.Settings.Avatar;
            Services.NavigateToAvatarPicker(AvatarPickerTarget.Own);
        };
        return view;
    }
    public override void Refresh() => view?.Update();
}
