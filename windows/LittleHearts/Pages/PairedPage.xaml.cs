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
    protected override UIElement? AvatarAnimationTarget => view?.AvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        view = new PairedView();
        view.Initialize(Services.Client, Services.LogPath);
        view.SettingsRequested += () => Services.Navigate(PanelPageRoute.Settings, drillIn: true);
        view.EditProfileRequested += () =>
        {
            Services.NameDraft = Services.Client.Profile.Name;
            Services.Navigate(PanelPageRoute.EditPartner, drillIn: true);
        };
        view.EditAvatarRequested += () =>
        {
            Services.AvatarDraft = Services.Client.Settings.Avatar;
            Services.NavigateToAvatarPicker(view.AvatarAnimationElement);
        };
        return view;
    }
    public override void Refresh() => view?.Update();
}
