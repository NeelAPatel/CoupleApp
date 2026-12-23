using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class EditPartnerPage : PanelPage
{
    public EditPartnerPage() => InitializeComponent();

    private ProfileView? view;
    public override PanelPageRoute Route => PanelPageRoute.EditPartner;
    public override bool HasBackButton => true;
    protected override UIElement? AvatarAnimationTarget => view?.AvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        Services.NameDraft ??= Services.Client.Profile.Name;
        view = new ProfileView(Services.Client, Services.NameDraft, Services.Client.Profile.Avatar ?? "", Services.Client.PartnerAvatarOverride);
        view.BackRequested += Services.GoBack;
        view.AvatarRequested += () =>
        {
            Services.NameDraft = view.PartnerName;
            Services.NavigateToAvatarPicker(view.AvatarAnimationElement, AvatarPickerTarget.Partner);
        };
        view.Saved += () => { Services.NameDraft = null; Services.AvatarDraft = null; Services.GoBack(); };
        return view;
    }
    public override void Refresh()
    {
        if (view is null || Services.AvatarDraft is null) return;
        view.SetAvatarOverride(Services.AvatarDraft);
        Services.AvatarDraft = null;
    }
}
