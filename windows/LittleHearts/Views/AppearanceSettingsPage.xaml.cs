using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed partial class AppearanceSettingsPage : UserControl
{
    private readonly SettingsPageContext context;
    private bool updating;

    public AppearanceSettingsPage(SettingsPageContext context)
    {
        InitializeComponent();
        this.context = context;
        Update();
    }

    public void Update()
    {
        updating = true;
        ThemeChoice.SelectedIndex = (int)context.Client.Settings.Theme;
        BackgroundChoice.SelectedIndex = (int)context.Client.Settings.Background;
        updating = false;
    }

    private async void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && ThemeChoice.SelectedIndex >= 0)
            await Run(() => context.Client.SetSettingsAsync(context.Client.Settings with { Theme = (AppTheme)ThemeChoice.SelectedIndex }));
    }

    private async void OnBackgroundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && BackgroundChoice.SelectedIndex >= 0)
            await Run(() => context.Client.SetSettingsAsync(context.Client.Settings with { Background = (AppBackground)BackgroundChoice.SelectedIndex }));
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
