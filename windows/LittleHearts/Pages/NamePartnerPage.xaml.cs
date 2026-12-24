using LittleHearts.Views;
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
        view = new AboutYouView(name, Services.Client.Settings.Avatar);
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

    private void Complete() => Services.Navigate(PanelPageRoute.Paired, drillIn: true);
}
