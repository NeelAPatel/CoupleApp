using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class ProfileView : UserControl
{
    private readonly CoupleClient client;
    private readonly bool editing;
    private readonly TextBox name = new() { Header = "Partner name", PlaceholderText = "Partner", MaxLength = 24 };
    private readonly Button avatarButton = new();
    private readonly TextBlock avatarText = new() { FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock error = new() { Text = "Could not save. Please try again.", TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
    private string avatar;

    public event Action? BackRequested;
    public event Action? AvatarRequested;
    public event Action? Saved;
    public string PartnerName { get => name.Text; set => name.Text = value; }
    public string Avatar { get => avatar; set { avatar = value; avatarText.Text = avatar; } }
    public UIElement AvatarAnimationElement => avatarText;

    public ProfileView(CoupleClient client, bool editing, string? initialName, string initialAvatar)
    {
        this.client = client;
        this.editing = editing;
        avatar = initialAvatar;
        var root = new StackPanel { Spacing = 12 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        if (editing)
        {
            var back = new Button { Content = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.ArrowLeft, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 20 } };
            ToolTipService.SetToolTip(back, "Back");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(back, "Back");
            back.Click += (_, _) => BackRequested?.Invoke();
            header.Children.Add(back);
        }
        header.Children.Add(new TextBlock
        {
            Text = editing ? "Edit partner" : "Name your partner",
            FontSize = 20,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        root.Children.Add(header);

        if (!editing)
        {
            var avatarRow = new Grid { MinHeight = 40 };
            avatarRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            avatarRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            avatarRow.Children.Add(new TextBlock { Text = "Your avatar", VerticalAlignment = VerticalAlignment.Center });
            var avatarContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            avatarContent.Children.Add(new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(19), Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorSecondaryBrush"], Child = avatarText });
            avatarContent.Children.Add(new TextBlock { Text = "Change", VerticalAlignment = VerticalAlignment.Center });
            avatarButton.Content = avatarContent;
            avatarButton.Click += (_, _) => AvatarRequested?.Invoke();
            ToolTipService.SetToolTip(avatarButton, "Choose your avatar");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(avatarButton, "Your avatar");
            Grid.SetColumn(avatarButton, 1);
            avatarRow.Children.Add(avatarButton);
            root.Children.Add(avatarRow);
        }

        name.Text = initialName ?? "";
        root.Children.Add(name);
        root.Children.Add(new TextBlock { Text = "Saved on this computer only." });
        root.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = editing ? "Cancel" : "Skip" };
        cancel.Click += async (_, _) =>
        {
            if (editing) BackRequested?.Invoke();
            else await Save();
        };
        actions.Children.Add(cancel);
        var save = new Button { Content = editing ? "Save" : "Continue", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        save.Click += async (_, _) => await Save();
        actions.Children.Add(save);
        root.Children.Add(actions);
        Content = root;
        Avatar = initialAvatar;
    }

    private async Task Save()
    {
        error.Visibility = Visibility.Collapsed;
        try
        {
            if (!editing)
                await client.SetSettingsAsync(client.Settings with { Avatar = avatar });
            await client.SetProfileAsync(new PartnerProfile(string.IsNullOrWhiteSpace(name.Text) ? "Partner" : name.Text.Trim()));
            Saved?.Invoke();
        }
        catch (Exception) { error.Visibility = Visibility.Visible; }
    }
}
