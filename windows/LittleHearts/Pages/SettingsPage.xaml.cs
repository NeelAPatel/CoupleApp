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
    public override bool HasBackButton => true;
    protected override UIElement? AvatarAnimationTarget => view?.AvatarAnimationElement;
    protected override UIElement? SettingsAvatarTarget => view?.AvatarAnimationElement;
    public UIElement? SettingsAvatar => view?.AvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        view = new SettingsView();
        view.Initialize(Services.Client, Services.LogPath, Services.Profile);
        view.EditAvatarRequested += () =>
        {
            Services.AvatarDraft = Services.Client.Settings.Avatar;
            Services.NavigateToAvatarPicker(view.AvatarAnimationElement, AvatarPickerTarget.Own);
        };
        return view;
    }
    public override void Refresh() => view?.Update();
    public Task ConfirmUnlinkAsync() => view?.ConfirmUnlinkAsync() ?? Task.CompletedTask;
}
