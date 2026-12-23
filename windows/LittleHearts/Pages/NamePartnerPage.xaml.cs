using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class NamePartnerPage : PanelPage
{
    public NamePartnerPage() => InitializeComponent();

    private AboutYouView? view;
    public override PanelPageRoute Route => PanelPageRoute.NamePartner;
    protected override UIElement? AvatarAnimationTarget => view?.AvatarAnimationElement;
    protected override UIElement BuildContent()
    {
        Services.NameDraft ??= Services.Client.OwnName ?? "";
        Services.AvatarDraft ??= Services.Client.Settings.Avatar;
        view = new AboutYouView(Services.NameDraft, Services.AvatarDraft);
        view.AvatarRequested += () =>
        {
            Services.NameDraft = view.OwnName;
            Services.AvatarDraft = view.Avatar;
            Services.NavigateToAvatarPicker(view.AvatarAnimationElement, AvatarPickerTarget.Own);
        };
        view.Skipped += async () =>
        {
            try { await Services.Client.SkipAboutYouAsync(); Complete(); }
            catch (Exception) { view.ShowError(); }
        };
        view.Continued += async () =>
        {
            try { await Services.Client.CompleteAboutYouAsync(view.OwnName, view.Avatar); Complete(); }
            catch (Exception) { view.ShowError(); }
        };
        return view;
    }

    private void Complete()
    {
        Services.NameDraft = null;
        Services.AvatarDraft = null;
        Services.Navigate(PanelPageRoute.Paired, drillIn: true);
    }

    public override void Refresh()
    {
        if (view is not null && Services.AvatarDraft is not null)
        {
            view.Avatar = Services.AvatarDraft;
            Services.AvatarDraft = null;
        }
    }
}
