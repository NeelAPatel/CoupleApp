using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class ProfileView : UserControl
{
    private readonly CoupleClient client;
    private readonly TextBox name = new() { PlaceholderText = "Your partner's name" };
    private readonly AvatarEditor avatarEditor = new(96, "partner");
    private readonly InfoBar error = new() { Title = "Couldn't save", Message = "Please try again.", Severity = InfoBarSeverity.Error, IsClosable = false, IsOpen = false };
    private string? avatarOverride;
    private bool updatingName;
    private bool nameDirty;

    public event Action? BackRequested;
    public event Action? AvatarRequested;
    public event Action? Saved;
    public string PartnerName { get => name.Text; set => name.Text = value; }
    public string? AvatarOverride => avatarOverride;

    public ProfileView(CoupleClient client, string initialName, string effectiveAvatar, string? initialAvatarOverride)
    {
        this.client = client;
        avatarOverride = initialAvatarOverride;
        var root = new StackPanel { Spacing = 14 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        header.Children.Add(new TextBlock { Text = "Edit partner", FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(header);

        avatarEditor.HorizontalAlignment = HorizontalAlignment.Center;
        avatarEditor.Avatar = effectiveAvatar;
        avatarEditor.Clicked += () => AvatarRequested?.Invoke();
        root.Children.Add(avatarEditor);
        root.Children.Add(new TextBlock { Text = "Only you see this.", Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"] });
        name.Text = initialName == "Partner" ? "" : initialName;
        NameInput.Configure(name);
        name.TextChanged += (_, _) =>
        {
            if (!updatingName) nameDirty = true;
        };
        root.Children.Add(name);
        var reset = new Button { Content = "Use their name and avatar", HorizontalAlignment = HorizontalAlignment.Left };
        reset.Click += async (_, _) => await Reset();
        root.Children.Add(reset);
        root.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = "Cancel" };
        cancel.Click += (_, _) => BackRequested?.Invoke();
        actions.Children.Add(cancel);
        var save = new Button { Content = "Save", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        save.Click += async (_, _) => await Save();
        actions.Children.Add(save);
        root.Children.Add(actions);
        Content = root;
    }

    public void SetAvatarOverride(string? value)
    {
        avatarOverride = value;
        avatarEditor.Avatar = value ?? client.Profile.Avatar ?? "";
    }

    public void UpdateFromClient()
    {
        if (!nameDirty && name.FocusState == FocusState.Unfocused)
        {
            var currentName = client.Profile.Name == "Partner" ? "" : client.Profile.Name;
            if (name.Text != currentName)
            {
                updatingName = true;
                name.Text = currentName;
                updatingName = false;
            }
        }

        if (avatarOverride is null)
            avatarEditor.Avatar = client.Profile.Avatar ?? "";
    }

    private async Task Save()
    {
        error.IsOpen = false;
        try
        {
            await client.SetProfileAsync(new PartnerProfile(name.Text, avatarOverride));
            Saved?.Invoke();
        }
        catch (Exception) { error.IsOpen = true; }
    }

    private async Task Reset()
    {
        error.IsOpen = false;
        try
        {
            await client.ResetPartnerProfileAsync();
            Saved?.Invoke();
        }
        catch (Exception) { error.IsOpen = true; }
    }
}
