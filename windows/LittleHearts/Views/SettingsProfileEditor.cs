using LittleHearts.Core;
using LittleHearts.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

/// <summary>The shared, unsaved profile editor used by both profile cards in Settings.</summary>
public sealed class SettingsProfileEditor : UserControl
{
    private readonly CoupleClient client;
    private readonly bool isPartner;
    private readonly AvatarPickerView avatarPicker;
    private readonly Button resetButton;
    private readonly TextBlock resetNotice = new()
    {
        Text = "Their current avatar will appear after you save.",
        TextWrapping = TextWrapping.Wrap,
        Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        Visibility = Visibility.Collapsed
    };
    private bool updatingName;
    private bool nameDirty;
    private bool avatarDirty;
    private bool resetToTheirProfile;
    private string? partnerAvatarOverride;

    public AvatarEditor AvatarPreview { get; } = new(104);
    public TextBox NameField { get; } = new();
    public string Avatar => AvatarPreview.Avatar;
    public string? PartnerAvatarOverride => partnerAvatarOverride;
    public bool ResetToTheirProfile => resetToTheirProfile;

    public SettingsProfileEditor(CoupleClient client, bool isPartner)
    {
        this.client = client;
        this.isPartner = isPartner;
        var initialName = isPartner ? PartnerName(client.Profile.Name) : client.OwnName ?? "";
        var initialAvatar = isPartner ? client.PartnerAvatarOverride ?? client.Profile.Avatar ?? "" : client.Settings.Avatar;
        partnerAvatarOverride = client.PartnerAvatarOverride;

        AvatarPreview.Avatar = initialAvatar;
        AvatarPreview.HorizontalAlignment = HorizontalAlignment.Center;
        AvatarPreview.IsTabStop = false;

        NameField.PlaceholderText = isPartner ? "Your partner's name" : "Your name";
        NameField.Text = initialName;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(NameField, NameField.PlaceholderText);
        NameInput.Configure(NameField);
        NameField.TextChanged += OnNameChanged;

        avatarPicker = new AvatarPickerView(initialAvatar, showHeader: false);
        avatarPicker.AvatarSelected += OnAvatarSelected;
        AvatarPreview.Clicked += avatarPicker.FocusSearch;

        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(AvatarPreview);
        content.Children.Add(NameField);
        content.Children.Add(new TextBlock
        {
            Text = isPartner ? "Only you see this." : "Your partner sees this with your next message.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        });
        content.Children.Add(avatarPicker);

        resetButton = new Button
        {
            Content = "Use their name and avatar",
            HorizontalAlignment = HorizontalAlignment.Left,
            Visibility = isPartner ? Visibility.Visible : Visibility.Collapsed
        };
        resetButton.Click += (_, _) => ResetDraftToTheirProfile();
        content.Children.Add(resetButton);
        content.Children.Add(resetNotice);
        Content = content;
    }

    public void UpdateFromClient()
    {
        if (!isPartner)
        {
            if (!nameDirty) UpdateName(client.OwnName ?? "");
            if (!avatarDirty) UpdateAvatar(client.Settings.Avatar, null);
            return;
        }

        if (!nameDirty && !resetToTheirProfile)
            UpdateName(PartnerName(client.Profile.Name));
        if (!avatarDirty && !resetToTheirProfile)
            UpdateAvatar(client.PartnerAvatarOverride ?? client.Profile.Avatar ?? "", client.PartnerAvatarOverride);
    }

    private void OnNameChanged(object sender, TextChangedEventArgs e)
    {
        if (updatingName) return;
        nameDirty = true;
        resetToTheirProfile = false;
        resetNotice.Visibility = Visibility.Collapsed;
    }

    private void OnAvatarSelected(string avatar)
    {
        AvatarPreview.Avatar = avatar;
        avatarDirty = true;
        resetToTheirProfile = false;
        resetNotice.Visibility = Visibility.Collapsed;
        if (isPartner) partnerAvatarOverride = avatar;
    }

    private void ResetDraftToTheirProfile()
    {
        UpdateName(PartnerName(string.IsNullOrWhiteSpace(client.PartnerName) ? "Partner" : client.PartnerName));
        partnerAvatarOverride = null;
        var remoteAvatarAvailable = client.PartnerAvatarOverride is null;
        UpdateAvatar(remoteAvatarAvailable ? client.Profile.Avatar ?? "" : "", null);
        resetNotice.Visibility = remoteAvatarAvailable ? Visibility.Collapsed : Visibility.Visible;
        nameDirty = true;
        avatarDirty = true;
        resetToTheirProfile = true;
    }

    private void UpdateName(string value)
    {
        if (NameField.Text == value) return;
        updatingName = true;
        NameField.Text = value;
        updatingName = false;
    }

    private void UpdateAvatar(string value, string? overrideValue)
    {
        AvatarPreview.Avatar = value;
        avatarPicker.SetCurrentAvatar(value);
        if (isPartner) partnerAvatarOverride = overrideValue;
    }

    private static string PartnerName(string name) => name == "Partner" ? "" : name;
}
