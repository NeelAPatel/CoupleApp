using LittleHearts.Views;
using Microsoft.UI.Xaml;

namespace LittleHearts.Pages;

public sealed partial class AvatarPickerPage : PanelPage
{
    public AvatarPickerPage() => InitializeComponent();

    private AvatarPickerView? view;
    public override PanelPageRoute Route => PanelPageRoute.AvatarPicker;
    public override bool HasBackButton => true;
    protected override UIElement BuildContent()
    {
        view = new AvatarPickerView(Services.AvatarDraft ?? Services.Client.Settings.Avatar, showHeader: true);
        view.AvatarSelected += OnAvatarSelected;
        return view;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        view!.SetCurrentAvatar(Services.AvatarDraft ?? Services.Client.Settings.Avatar);
    }

    private void OnAvatarSelected(string avatar)
    {
        Services.AvatarDraft = avatar;
        Services.GoBack();
    }
}
