using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed class SettingsProfileEditor : UserControl
{
    private readonly CoupleClient client;
    private readonly bool isPartner;
    private readonly AvatarPickerView picker;
    private readonly ToggleSwitch nameSwitch = new();
    private readonly ToggleSwitch emojiSwitch = new();
    private readonly TextBlock remoteName = new();
    private readonly TextBlock remoteEmoji = new();
    private string shownName = "";
    private string nameDraft = "";
    private string avatarDraft = "";
    private bool changing;
    private bool nameDirty;
    private bool avatarDirty;
    private string avatar;
    public TextBox NameField { get; } = new();
    public string Avatar => avatar;
    public bool UseTheirName => isPartner && nameSwitch.IsOn;
    public string? PartnerAvatarOverride => emojiSwitch.IsOn ? null : avatar;
    public bool ResetToTheirProfile => UseTheirName && emojiSwitch.IsOn;

    public SettingsProfileEditor(CoupleClient client, bool isPartner)
    {
        this.client = client;
        this.isPartner = isPartner;
        avatar = isPartner ? client.Profile.Avatar ?? "" : client.Settings.Avatar;
        nameSwitch.IsOn = isPartner && !client.HasPartnerNameOverride;
        emojiSwitch.IsOn = isPartner && client.PartnerAvatarOverride is null;
        NameField.PlaceholderText = isPartner ? "Your partner's name" : "Your name";
        NameInput.Configure(NameField);
        SetName(isPartner ? (nameSwitch.IsOn ? RemoteName() : client.Profile.Name) : client.OwnName ?? "");
        if (emojiSwitch.IsOn) avatar = client.PartnerOwnAvatar;
        nameDraft = NameField.Text;
        avatarDraft = avatar;
        picker = new AvatarPickerView(avatar, false);
        picker.AvatarSelected += value => {
            avatar = value; avatarDirty = true;
            if (emojiSwitch.IsOn) { changing = true; emojiSwitch.IsOn = false; changing = false; }
        };
        NameField.TextChanged += (_, _) => {
            if (NameField.Text == shownName) return;
            shownName = NameField.Text; nameDirty = true;
            if (nameSwitch.IsOn) { changing = true; nameSwitch.IsOn = false; changing = false; }
        };
        nameSwitch.Toggled += (_, _) => {
            if (changing) return;
            nameDirty = true;
            if (nameSwitch.IsOn) { nameDraft = NameField.Text; SetName(RemoteName()); }
            else SetName(nameDraft);
        };
        emojiSwitch.Toggled += (_, _) => {
            if (changing) return;
            avatarDirty = true;
            if (emojiSwitch.IsOn) { avatarDraft = avatar; SetAvatar(client.PartnerOwnAvatar); }
            else SetAvatar(avatarDraft);
        };
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(picker);
        content.Children.Add(new TextBlock { Text = "Name" });
        content.Children.Add(NameField);
        if (isPartner)
        {
            var rows = new StackPanel { Spacing = 8 };
            rows.Children.Add(new TextBlock { Text = "Use what your partner chose", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            rows.Children.Add(Row("Their name", remoteName, nameSwitch));
            rows.Children.Add(Row("Their emoji", remoteEmoji, emojiSwitch));
            content.Children.Add(new Border { BorderThickness = new Thickness(1), BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"], CornerRadius = new CornerRadius(8), Padding = new Thickness(12), Child = rows });
        }
        content.Children.Add(new TextBlock { Text = isPartner ? "Only you see these changes." : "Your partner sees this with your next message.", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] });
        Content = content;
        RefreshRemote();
    }
    private static UIElement Row(string title, TextBlock value, ToggleSwitch toggle)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var labels = new StackPanel(); labels.Children.Add(new TextBlock { Text = title }); labels.Children.Add(value);
        grid.Children.Add(labels); grid.Children.Add(toggle); Grid.SetColumn(toggle, 1);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(toggle, title);
        return grid;
    }
    private string RemoteName() => client.PartnerName is null or "Partner" ? "" : client.PartnerName;
    private void RefreshRemote()
    {
        var name = RemoteName(); var emoji = client.PartnerOwnAvatar;
        remoteName.Text = string.IsNullOrWhiteSpace(name) ? "Not sent yet" : name;
        remoteEmoji.Text = client.HasPartnerSentAvatar ? emoji : "Not sent yet";
        nameSwitch.IsEnabled = !string.IsNullOrWhiteSpace(name) || !nameSwitch.IsOn;
        emojiSwitch.IsEnabled = client.HasPartnerSentAvatar || !emojiSwitch.IsOn;
    }
    private void SetName(string value) { shownName = value; NameField.Text = value; }
    private void SetAvatar(string value) { avatar = value; picker.SetCurrentAvatar(value); }
    public void UpdateFromClient()
    {
        RefreshRemote();
        if (!nameDirty) SetName(isPartner ? (nameSwitch.IsOn ? RemoteName() : client.Profile.Name) : client.OwnName ?? "");
        if (!avatarDirty) SetAvatar(isPartner ? (emojiSwitch.IsOn ? client.PartnerOwnAvatar : client.Profile.Avatar ?? "") : client.Settings.Avatar);
    }
}
