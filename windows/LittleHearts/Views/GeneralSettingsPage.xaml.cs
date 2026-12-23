using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class GeneralSettingsPage : UserControl
{
    private readonly SettingsPageContext context;
    private bool updating;

    public GeneralSettingsPage(SettingsPageContext context)
    {
        InitializeComponent();
        this.context = context;
        Update();
    }

    public void Update()
    {
        updating = true;
        ClearChoice.SelectedIndex = (int)context.Client.Settings.AutoClear;
        TaskbarSwitch.IsOn = context.Client.Settings.ShowInTaskbar;
        LoginSwitch.IsOn = context.Client.Settings.StartAtLogin;
        updating = false;
    }

    private async void OnClearChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && ClearChoice.SelectedIndex >= 0)
            await Run(() => context.Client.SetSettingsAsync(context.Client.Settings with { AutoClear = (AutoClear)ClearChoice.SelectedIndex }));
    }

    private async void OnLoginChanged(object sender, RoutedEventArgs e)
    {
        if (updating) return;
        var enabled = LoginSwitch.IsOn;
        await Run(async () =>
        {
            LoginRegistration.Apply(enabled, context.Profile);
            await context.Client.SetSettingsAsync(context.Client.Settings with { StartAtLogin = enabled });
        });
    }

    private async void OnTaskbarChanged(object sender, RoutedEventArgs e)
    {
        if (!updating)
            await Run(() => context.Client.SetSettingsAsync(context.Client.Settings with { ShowInTaskbar = TaskbarSwitch.IsOn }));
    }

    private async Task Run(Func<Task> action)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        try { await action(); }
        catch (Exception)
        {
            ErrorText.Visibility = Visibility.Visible;
            Update();
        }
    }
}
