using LittleHearts.Core;
using LittleHearts.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Pages;

public sealed partial class PairedPage : PanelPage
{
    public PairedPage() => InitializeComponent();

    private PairedView? view;
    public override PanelPageRoute Route => PanelPageRoute.Paired;
    protected override UIElement BuildContent()
    {
        view = new PairedView();
        view.Initialize(Services.Client, Services.LogPath);
        view.Loaded += (_, _) => TryFocusComposer();
        view.SettingsRequested += () => Services.NavigateToSettings();
        return view;
    }
    private bool focusPending;
    protected override void FocusOnArrival() => RequestComposerFocus();
    public override void PanelOpened() => RequestComposerFocus();
    private void RequestComposerFocus()
    {
        focusPending = true;
        TryFocusComposer();
    }
    private void TryFocusComposer()
    {
        if (!focusPending || view?.IsLoaded != true)
            return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (focusPending && IsLoaded && view?.IsLoaded == true)
            {
                focusPending = false;
                view.FocusComposer();
            }
        });
    }
    public override void Refresh() => view?.Update();
}
