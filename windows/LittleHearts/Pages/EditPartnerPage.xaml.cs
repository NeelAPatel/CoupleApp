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
    protected override UIElement BuildContent()
    {
        Services.NameDraft ??= Services.Client.Profile.Name;
        view = new ProfileView(Services.Client, true, Services.NameDraft, Services.Client.Profile.Avatar);
        view.BackRequested += Services.GoBack;
        view.Saved += () => { Services.NameDraft = null; Services.GoBack(); };
        return view;
    }
}
