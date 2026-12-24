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
        var name = Services.Client.OwnName ?? "";
#if DEBUG
        if (name.Length == 0) name = Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_NAME") ?? "";
#endif
        var defaultName = DefaultName.ForWindows(TrayController.BuildLabelSuffix, AccountName.FullName(), Environment.UserName);
        if (name.Length == 0) name = defaultName;
        view = new AboutYouView(name, Services.Client.Settings.Avatar, Services.Client.OwnName ?? defaultName);
        view.Skipped += async () =>
        {
            try { await Services.Client.SkipAboutYouAsync(defaultName); Complete(); }
            catch (Exception) { view.ShowError(); }
        };
        view.Continued += async () =>
        {
            try { var ownName = string.IsNullOrWhiteSpace(view.OwnName) ? Services.Client.OwnName ?? defaultName : view.OwnName;
                await Services.Client.CompleteAboutYouAsync(ownName, view.Avatar);
                Complete(); }
            catch (Exception) { view.ShowError(); }
        };
        return view;
    }

    private void Complete() => Services.Navigate(PanelPageRoute.Paired, drillIn: true);
}
