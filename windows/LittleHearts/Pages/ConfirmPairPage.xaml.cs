using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class ConfirmPairPage : PanelPage
{
    public ConfirmPairPage() => InitializeComponent();

    private ConfirmPairView? view;
    public override PanelPageRoute Route => PanelPageRoute.ConfirmPair;
    protected override UIElement BuildContent()
    {
        view = new ConfirmPairView(Services.Client);
        return view;
    }
    public override void Refresh() => view?.Update();
}
