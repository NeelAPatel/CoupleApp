using LittleHearts.Core;
using LittleHearts.Pages;
using LittleHearts.Views;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;
using System.Runtime.InteropServices;

namespace LittleHearts;

public sealed partial class SettingsWindow : Window
{
    private readonly CoupleClient client;
    private readonly SettingsPageContext context;
    private readonly AppWindow appWindow;
    private bool showingAvatarPicker;

    public SettingsWindow(CoupleClient client, string logPath, string profile)
    {
        InitializeComponent();
        this.client = client;
        context = new SettingsPageContext(client, logPath, profile, ShowAvatarPicker);

        Title = "Settings";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        SystemBackdrop = new MicaBackdrop();

        appWindow = AppWindow.GetFromWindowId(
            Microsoft.UI.Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)));
        appWindow.IsShownInSwitchers = true;
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            var dpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
            var scale = (dpi == 0 ? 96 : dpi) / 96.0;
            presenter.PreferredMinimumWidth = (int)Math.Ceiling(760 * scale);
            presenter.PreferredMinimumHeight = (int)Math.Ceiling(560 * scale);
        }

        var currentDpi = GetDpiForWindow(WindowNative.GetWindowHandle(this));
        var currentScale = (currentDpi == 0 ? 96 : currentDpi) / 96.0;
        var workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min(workArea.Width, (int)Math.Ceiling(1000 * currentScale));
        var height = Math.Min(workArea.Height, (int)Math.Ceiling(740 * currentScale));
        var x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
        var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));

        client.Changed += OnClientChanged;
        Closed += (_, _) => client.Changed -= OnClientChanged;
        UpdateFromClient();
    }

    public async Task ConfirmUnlinkAsync()
    {
        if (!WindowRoot.IsLoaded)
        {
            var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            RoutedEventHandler? handler = null;
            handler = (_, _) =>
            {
                WindowRoot.Loaded -= handler;
                loaded.TrySetResult();
            };
            WindowRoot.Loaded += handler;
            await loaded.Task;
        }

        if (client.State != ClientState.Paired) return;
        SettingsNavigation.SelectedItem = ProfileItem;
        var selectionReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => selectionReady.TrySetResult());
        await selectionReady.Task;
        if (PageHost.Children.FirstOrDefault() is ProfileSettingsPage profilePage)
            await profilePage.ConfirmUnlinkAsync();
    }

    private void OnClientChanged()
    {
        DispatcherQueue.TryEnqueue(UpdateFromClient);
    }

    private void UpdateFromClient()
    {
        WindowRoot.RequestedTheme = client.Settings.Theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        HeaderAvatar.Text = client.Settings.Avatar;
        HeaderName.Text = client.OwnName ?? "Your profile";

        var paired = client.State == ClientState.Paired;
        ProfileItem.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
        if (SettingsNavigation.SelectedItem is null)
            SettingsNavigation.SelectedItem = paired ? ProfileItem : GeneralItem;
        if (!paired && ReferenceEquals(SettingsNavigation.SelectedItem, ProfileItem))
            SettingsNavigation.SelectedItem = GeneralItem;
        if (!paired && showingAvatarPicker)
            ReturnFromAvatarPicker();

        if (showingAvatarPicker) return;
        switch (PageHost.Children.FirstOrDefault())
        {
            case ProfileSettingsPage page: page.Update(); break;
            case GeneralSettingsPage page: page.Update(); break;
            case AppearanceSettingsPage page: page.Update(); break;
            case AboutSettingsPage page: page.Update(); break;
        }
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item || item.Tag is not string tag) return;
        showingAvatarPicker = false;
        AppTitleBar.IsBackButtonVisible = false;
        ShowPage(tag);
    }

    private void ShowPage(string tag)
    {
        UIElement page = tag switch
        {
            "Profile" when client.State == ClientState.Paired => new ProfileSettingsPage(context),
            "Appearance" => new AppearanceSettingsPage(context),
            "About" => new AboutSettingsPage(context),
            _ => new GeneralSettingsPage(context)
        };
        PageHost.Children.Clear();
        PageHost.Children.Add(page);
    }

    private void ShowAvatarPicker()
    {
        if (client.State != ClientState.Paired) return;
        showingAvatarPicker = true;
        AppTitleBar.IsBackButtonVisible = true;

        var error = new TextBlock
        {
            Text = "Could not save. Please try again.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"],
            Visibility = Visibility.Collapsed
        };
        var picker = new AvatarPickerView(client.Settings.Avatar);
        picker.AvatarSelected += async avatar =>
        {
            error.Visibility = Visibility.Collapsed;
            try
            {
                await client.SetSettingsAsync(client.Settings with { Avatar = avatar });
                ReturnFromAvatarPicker();
            }
            catch (Exception)
            {
                error.Visibility = Visibility.Visible;
            }
        };

        var content = new StackPanel { Padding = new Thickness(32, 24, 32, 24), Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        content.Children.Add(picker);
        content.Children.Add(error);
        PageHost.Children.Clear();
        PageHost.Children.Add(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content });
    }

    private void OnBackRequested(TitleBar sender, object args)
    {
        if (showingAvatarPicker) ReturnFromAvatarPicker();
    }

    private void ReturnFromAvatarPicker()
    {
        showingAvatarPicker = false;
        AppTitleBar.IsBackButtonVisible = false;
        if (SettingsNavigation.SelectedItem is NavigationViewItem selected && selected.Tag is string tag)
            ShowPage(tag);
        else
            ShowPage("General");
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
}
