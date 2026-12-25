using LittleHearts.Views;
using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class NamePartnerPage : PanelPage
{
    public NamePartnerPage() => InitializeComponent();

    private AboutYouView? view;
    public override PanelPageRoute Route => PanelPageRoute.NamePartner;
    protected override UIElement BuildContent()
    {
        var defaultName = DefaultName.ForWindows(TrayController.BuildLabelSuffix, AccountName.FullName(), Environment.UserName);
        view = new AboutYouView(defaultName, new AppSettings().Avatar, defaultName);
        view.Skipped += async () =>
        {
            try
            {
                await Services.Client.SkipAboutYouAsync(defaultName);
                Complete();
            }
            catch (Exception) { view.ShowError(); }
        };
        view.Continued += async () =>
        {
            try
            {
                await Services.Client.CompleteAboutYouAsync(view.OwnName, view.Avatar);
                Complete();
            }
            catch (Exception) { view.ShowError(); }
        };
        return view;
    }

    private void Complete() => Services.Navigate(PanelPageRoute.Paired, drillIn: true);
}
