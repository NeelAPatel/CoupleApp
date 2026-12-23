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
    protected override UIElement? AvatarAnimationTarget => Services.AvatarTarget == AvatarPickerTarget.Own ? view?.OwnAvatarAnimationElement : view?.AvatarAnimationElement;
    protected override UIElement? SettingsAvatarTarget => view?.OwnAvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        view = new PairedView();
        view.Initialize(Services.Client, Services.LogPath);
        view.SettingsRequested += () => Services.NavigateToSettings(view.OwnAvatarAnimationElement);
        view.EditProfileRequested += () =>
        {
            Services.NameDraft = Services.Client.Profile.Name;
            Services.AvatarDraft = null;
            Services.Navigate(PanelPageRoute.EditPartner, drillIn: true);
        };
        view.EditOwnAvatarRequested += () =>
        {
            Services.AvatarDraft = Services.Client.Settings.Avatar;
            Services.NavigateToAvatarPicker(view.OwnAvatarAnimationElement, AvatarPickerTarget.Own);
        };
        return view;
    }
    public override void Refresh() => view?.Update();
}
