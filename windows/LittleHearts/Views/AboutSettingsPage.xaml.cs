using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class AboutSettingsPage : UserControl
{
    private readonly SettingsPageContext context;

    public AboutSettingsPage(SettingsPageContext context)
    {
        InitializeComponent();
        this.context = context;
        Update();
    }

    public void Update()
    {
        VersionText.Text = typeof(AboutSettingsPage).Assembly.GetName().Version?.ToString(3) ?? "—";
        SupportId.Text = context.Client.SupportId ?? "—";
    }

    private void OnCopySupportId(object sender, RoutedEventArgs e)
    {
        if (context.Client.SupportId is not { Length: > 0 } id) return;
        var data = new Windows.ApplicationModel.DataTransfer.DataPackage();
        data.SetText(id);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(data);
    }

    private void OnSendLog(object sender, RoutedEventArgs e) => Helpers.OpenLog(context.LogPath);
}
