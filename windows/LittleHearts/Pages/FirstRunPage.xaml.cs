using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class FirstRunPage : PanelPage
{
    public FirstRunPage() => InitializeComponent();

    private UnpairedView? view;
    public override PanelPageRoute Route => PanelPageRoute.FirstRun;

    protected override UIElement BuildContent()
    {
        view = new UnpairedView();
        view.Initialize(Services.Client, Services.LogPath);
        view.SettingsRequested += () => Services.Navigate(PanelPageRoute.Settings, drillIn: true);
        view.EnterCodeRequested += () => Services.Navigate(PanelPageRoute.EnterCode);
        return view;
    }

    public override void Refresh() => view?.Update();
}
