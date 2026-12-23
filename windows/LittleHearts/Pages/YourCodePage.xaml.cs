using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class YourCodePage : PanelPage
{
    public YourCodePage() => InitializeComponent();

    private PairingView? view;
    public override PanelPageRoute Route => PanelPageRoute.YourCode;
    protected override UIElement BuildContent()
    {
        view = new PairingView();
        view.Initialize(Services.Client);
        return view;
    }
    public override void Refresh() => view?.Update();
}
