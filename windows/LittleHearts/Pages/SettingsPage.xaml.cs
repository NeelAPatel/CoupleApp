using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class SettingsPage : PanelPage
{
    public SettingsPage() => InitializeComponent();

    private SettingsView? view;
    public override PanelPageRoute Route => PanelPageRoute.Settings;
    protected override UIElement? AvatarAnimationTarget => view?.AvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        view = new SettingsView();
        view.Initialize(Services.Client, Services.LogPath, Services.Profile);
        view.BackRequested += Services.GoBack;
        view.EditProfileRequested += picker =>
        {
            if (picker)
            {
                Services.AvatarDraft = Services.Client.Settings.Avatar;
                Services.NavigateToAvatarPicker(view.AvatarAnimationElement);
            }
            else
            {
                Services.NameDraft = Services.Client.Profile.Name;
                Services.Navigate(PanelPageRoute.EditPartner, drillIn: true);
            }
        };
        return view;
    }
    public override void Refresh() => view?.Update();
    public Task ConfirmUnlinkAsync() => view?.ConfirmUnlinkAsync() ?? Task.CompletedTask;
}
