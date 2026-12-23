using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class NamePartnerPage : PanelPage
{
    public NamePartnerPage() => InitializeComponent();

    private ProfileView? view;
    public override PanelPageRoute Route => PanelPageRoute.NamePartner;
    protected override UIElement BuildContent()
    {
        Services.NameDraft ??= Services.Client.Profile.Name == "Partner" ? "" : Services.Client.Profile.Name;
        Services.AvatarDraft ??= Services.Client.Settings.Avatar;
        view = new ProfileView(Services.Client, false, Services.NameDraft, Services.AvatarDraft);
        view.AvatarRequested += () =>
        {
            Services.NameDraft = view.PartnerName;
            Services.AvatarDraft = view.Avatar;
            Services.NavigateToAvatarPicker(view.AvatarAnimationElement);
        };
        view.Saved += () =>
        {
            Services.NameDraft = null;
            Services.AvatarDraft = null;
            Services.Navigate(PanelPageRoute.Paired, drillIn: true);
        };
        return view;
    }

    public override void Refresh()
    {
        if (view is not null && Services.AvatarDraft is not null)
            view.Avatar = Services.AvatarDraft;
    }
}
