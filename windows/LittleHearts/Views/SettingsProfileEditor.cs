using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using CommunityToolkit.WinUI.Controls;

namespace LittleHearts.Views;

public sealed class SettingsProfileEditor : UserControl
{
    private readonly CoupleClient client;
    private readonly bool isPartner;
    private readonly AvatarPickerView picker;
    private readonly ToggleSwitch nameSwitch = new();
    private readonly ToggleSwitch emojiSwitch = new();
    private readonly SettingsCard remoteNameCard = new();
    private readonly SettingsCard remoteEmojiCard = new();
    private string shownName = "";
    private string nameDraft = "";
    private string avatarDraft = "";
    private bool changing;
    private bool nameDirty;
    private bool avatarDirty;
    private string avatar;
    private readonly Button removeEmoji = new() { Content = "Remove emoji" };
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
        if (emojiSwitch.IsOn)
            avatar = client.PartnerOwnAvatar;
        nameDraft = NameField.Text;
        avatarDraft = avatar;
        picker = new AvatarPickerView(avatar, false);
        picker.AvatarSelected += value =>
        {
            avatar = value;
            removeEmoji.Visibility = Visibility.Visible;
            avatarDirty = true;
            if (emojiSwitch.IsOn)
            {
                changing = true;
                emojiSwitch.IsOn = false;
                changing = false;
            }
        };
        NameField.TextChanged += (_, _) =>
        {
            if (NameField.Text == shownName)
                return;
            shownName = NameField.Text;
            nameDirty = true;
            if (nameSwitch.IsOn)
            {
                changing = true;
                nameSwitch.IsOn = false;
                changing = false;
            }
        };
        nameSwitch.Toggled += (_, _) =>
        {
            if (changing)
                return;
            nameDirty = true;
            if (nameSwitch.IsOn)
            {
                nameDraft = NameField.Text;
                SetName(RemoteName());
            }
            else
                SetName(nameDraft);
        };
        emojiSwitch.Toggled += (_, _) =>
        {
            if (changing)
                return;
            avatarDirty = true;
            if (emojiSwitch.IsOn)
            {
                avatarDraft = avatar;
                SetAvatar(client.PartnerOwnAvatar);
            }
            else
                SetAvatar(avatarDraft);
        };
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(picker);
        content.Children.Add(removeEmoji);
        removeEmoji.Click += (_, _) => { avatarDirty = true; if (emojiSwitch.IsOn) { changing = true; emojiSwitch.IsOn = false; changing = false; } SetAvatar(""); };
        content.Children.Add(new TextBlock { Text = "Name" });
        content.Children.Add(NameField);
        if (isPartner)
        {
            ConfigurePartnerSwitch(nameSwitch, "Their name");
            ConfigurePartnerSwitch(emojiSwitch, "Their emoji");
            var rows = new StackPanel { Spacing = 10 };
            rows.Children.Add(new TextBlock { Text = "Use what your partner chose", Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"], Margin = new Thickness(2, 12, 0, 0) });
            remoteNameCard.Header = "Their name";
            remoteNameCard.Content = nameSwitch;
            remoteNameCard.Description = "";
            remoteEmojiCard.Header = "Their emoji";
            remoteEmojiCard.Content = emojiSwitch;
            remoteEmojiCard.Description = "";
            rows.Children.Add(remoteNameCard);
            rows.Children.Add(remoteEmojiCard);
            content.Children.Add(rows);
        }
        content.Children.Add(new TextBlock { Text = isPartner ? "Only you see these changes." : "Your partner sees this with your next message.", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] });
        Content = content;
        RefreshRemote();
    }
    private static void ConfigurePartnerSwitch(ToggleSwitch toggle, string name)
    {
        toggle.MinWidth = 0;
        toggle.OnContent = "On";
        toggle.OffContent = "Off";
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(toggle, name);
    }
    private string RemoteName() => client.PartnerName is null or "Partner" ? "" : client.PartnerName;
    private void RefreshRemote()
    {
        var name = RemoteName();
        var emoji = client.PartnerOwnAvatar;
        remoteNameCard.Description = string.IsNullOrWhiteSpace(name) ? "Not sent yet" : name;
        remoteEmojiCard.Description = !client.HasPartnerSentAvatar ? "Uses the app icon when no emoji is set" : AvatarEmoji.CanDisplay(emoji) ? emoji : "Uses the app icon";
        nameSwitch.OnContent = string.IsNullOrWhiteSpace(name) ? "" : "On";
        nameSwitch.IsEnabled = !string.IsNullOrWhiteSpace(name) || !nameSwitch.IsOn;
        emojiSwitch.IsEnabled = true;
        removeEmoji.Visibility = string.IsNullOrEmpty(avatar) ? Visibility.Collapsed : Visibility.Visible;
    }
    private void SetName(string value)
    {
        shownName = value;
        NameField.Text = value;
    }
    private void SetAvatar(string value)
    {
        avatar = value;
        picker.SetCurrentAvatar(value);
        removeEmoji.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
    }
    public void UpdateFromClient()
    {
        RefreshRemote();
        if (!nameDirty || (isPartner && nameSwitch.IsOn))
            SetName(isPartner ? (nameSwitch.IsOn ? RemoteName() : client.Profile.Name) : client.OwnName ?? "");
        if (!avatarDirty || (isPartner && emojiSwitch.IsOn))
            SetAvatar(isPartner ? (emojiSwitch.IsOn ? client.PartnerOwnAvatar : client.Profile.Avatar ?? "") : client.Settings.Avatar);
    }
}
