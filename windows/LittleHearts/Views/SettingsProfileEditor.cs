using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

/// <summary>The shared, unsaved profile editor used by both profile cards in Settings.</summary>
public sealed class SettingsProfileEditor : UserControl
{
    private sealed record ProfileDraft(string Name, string Avatar, string? AvatarOverride);

    private readonly CoupleClient client;
    private readonly bool isPartner;
    private readonly AvatarPickerView avatarPicker;
    private readonly ToggleButton useTheirProfileToggle;
    private readonly FluentIcons.WinUI.FluentIcon useTheirProfileCheck;
    private readonly ProfileDraft initialDraft;
    private ProfileDraft? draftBeforeUseTheirProfile;
    // TextChanged arrives after the assignment returns, so a flag can't tell our writes from typing.
    private string shownName = "";
    private bool changingToggle;
    private bool nameDirty;
    private bool avatarDirty;
    private bool resetToTheirProfile;
    private string? partnerAvatarOverride;

    public AvatarEditor AvatarPreview { get; } = new(104, isEditable: false);
    public TextBox NameField { get; } = new();
    public string Avatar => AvatarPreview.Avatar;
    public string? PartnerAvatarOverride => partnerAvatarOverride;
    public bool ResetToTheirProfile => resetToTheirProfile;

    public SettingsProfileEditor(CoupleClient client, bool isPartner)
    {
        this.client = client;
        this.isPartner = isPartner;

        var useTheirProfileInitially = isPartner && !client.HasPartnerNameOverride && client.PartnerAvatarOverride is null;
        var initialName = isPartner
            ? useTheirProfileInitially ? RemotePartnerName() : LocalPartnerName()
            : client.OwnName ?? "";
        var initialAvatar = isPartner
            ? useTheirProfileInitially ? client.PartnerOwnAvatar : client.Profile.Avatar ?? ""
            : client.Settings.Avatar;
        partnerAvatarOverride = isPartner ? client.PartnerAvatarOverride : null;

        AvatarPreview.Avatar = initialAvatar;
        AvatarPreview.HorizontalAlignment = HorizontalAlignment.Center;
        AvatarPreview.IsTabStop = false;

        NameField.PlaceholderText = isPartner ? "Your partner's name" : "Your name";
        NameField.Text = shownName = initialName;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(NameField, NameField.PlaceholderText);
        NameInput.Configure(NameField);
        NameField.TextChanged += OnNameChanged;

        avatarPicker = new AvatarPickerView(initialAvatar, showHeader: false);
        avatarPicker.AvatarSelected += OnAvatarSelected;

        var toggleContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        useTheirProfileCheck = new FluentIcons.WinUI.FluentIcon { Icon = FluentIcons.Common.Icon.Checkmark, IconVariant = FluentIcons.Common.IconVariant.Regular, FontSize = 16 };
        toggleContent.Children.Add(useTheirProfileCheck);
        toggleContent.Children.Add(new TextBlock { Text = "Use their name and avatar", VerticalAlignment = VerticalAlignment.Center });
        useTheirProfileToggle = new ToggleButton
        {
            Content = toggleContent,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsChecked = useTheirProfileInitially,
            Visibility = isPartner ? Visibility.Visible : Visibility.Collapsed
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(useTheirProfileToggle, "Use their name and avatar");
        resetToTheirProfile = useTheirProfileInitially;
        UpdateToggleVisual();

        initialDraft = CaptureDraft();
        draftBeforeUseTheirProfile = useTheirProfileInitially ? initialDraft : null;
        useTheirProfileToggle.Checked += OnUseTheirProfileChecked;
        useTheirProfileToggle.Unchecked += OnUseTheirProfileUnchecked;

        var content = new Grid { RowSpacing = 8, VerticalAlignment = VerticalAlignment.Stretch };
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        content.Children.Add(AvatarPreview);
        Grid.SetRow(AvatarPreview, 0);
        content.Children.Add(NameField);
        Grid.SetRow(NameField, 1);
        content.Children.Add(useTheirProfileToggle);
        Grid.SetRow(useTheirProfileToggle, 2);

        var visibilityNote = new TextBlock
        {
            Text = isPartner ? "Only you see this." : "Your partner sees this with your next message.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        };
        content.Children.Add(visibilityNote);
        Grid.SetRow(visibilityNote, 3);

        content.Children.Add(avatarPicker);
        Grid.SetRow(avatarPicker, 4);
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

        if (!nameDirty)
            UpdateName(resetToTheirProfile ? RemotePartnerName() : LocalPartnerName());
        if (!avatarDirty)
            UpdateAvatar(resetToTheirProfile ? client.PartnerOwnAvatar : client.Profile.Avatar ?? "",
                resetToTheirProfile ? null : client.PartnerAvatarOverride);
    }

    private void OnNameChanged(object sender, TextChangedEventArgs e)
    {
        if (NameField.Text == shownName) return;
        shownName = NameField.Text;
        nameDirty = true;
        if (resetToTheirProfile) TurnOffForDirectEdit();
    }

    private void OnAvatarSelected(string avatar)
    {
        AvatarPreview.Avatar = avatar;
        avatarDirty = true;
        if (isPartner)
        {
            partnerAvatarOverride = avatar;
            if (resetToTheirProfile) TurnOffForDirectEdit();
        }
    }

    private void OnUseTheirProfileChecked(object sender, RoutedEventArgs e)
    {
        if (changingToggle || !isPartner) return;
        draftBeforeUseTheirProfile = CaptureDraft();
        resetToTheirProfile = true;
        nameDirty = false;
        avatarDirty = false;
        UpdateName(RemotePartnerName());
        partnerAvatarOverride = null;
        UpdateAvatar(client.PartnerOwnAvatar, null);
        UpdateToggleVisual();
    }

    private void OnUseTheirProfileUnchecked(object sender, RoutedEventArgs e)
    {
        if (changingToggle || !isPartner) return;
        var draft = draftBeforeUseTheirProfile ?? initialDraft;
        resetToTheirProfile = false;
        nameDirty = true;
        avatarDirty = true;
        RestoreDraft(draft);
        draftBeforeUseTheirProfile = null;
        UpdateToggleVisual();
    }

    private void TurnOffForDirectEdit()
    {
        resetToTheirProfile = false;
        draftBeforeUseTheirProfile = null;
        changingToggle = true;
        useTheirProfileToggle.IsChecked = false;
        changingToggle = false;
        UpdateToggleVisual();
    }

    private void UpdateToggleVisual()
    {
        useTheirProfileCheck.Visibility = resetToTheirProfile ? Visibility.Visible : Visibility.Collapsed;
    }

    private ProfileDraft CaptureDraft() => new(NameField.Text, AvatarPreview.Avatar, partnerAvatarOverride);

    private void RestoreDraft(ProfileDraft draft)
    {
        UpdateName(draft.Name);
        partnerAvatarOverride = draft.AvatarOverride;
        UpdateAvatar(draft.Avatar, draft.AvatarOverride);
    }

    private void UpdateName(string value)
    {
        if (NameField.Text == value) return;
        NameField.Text = shownName = value;
    }

    private void UpdateAvatar(string value, string? overrideValue)
    {
        AvatarPreview.Avatar = value;
        avatarPicker.SetCurrentAvatar(value);
        if (isPartner) partnerAvatarOverride = overrideValue;
    }

    private string RemotePartnerName() => PartnerName(client.PartnerName ?? "");

    private string LocalPartnerName() => client.HasPartnerNameOverride ? client.Profile.Name : PartnerName(client.Profile.Name);

    private static string PartnerName(string name) => name == "Partner" ? "" : name;
}
