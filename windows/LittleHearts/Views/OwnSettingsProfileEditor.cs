using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class OwnSettingsProfileEditor : UserControl
{
    public AvatarEditor AvatarPreview { get; } = new(88);
    public TextBox NameField { get; } = new() { PlaceholderText = "Your name" };
    public bool IsNameDirty { get; private set; }

    public event Action? AvatarRequested;
    public event Action<string>? NameChanged;

    private bool updating;

    public OwnSettingsProfileEditor(string? initialName, string avatar)
    {
        AvatarPreview.Avatar = avatar;
        AvatarPreview.Clicked += () => AvatarRequested?.Invoke();

        NameField.Text = initialName ?? "";
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(NameField, "Your name");
        NameInput.Configure(NameField);
        NameField.TextChanged += OnNameTextChanged;

        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(new TextBlock
        {
            Text = "Edit your profile",
            FontSize = 22,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        });
        AvatarPreview.HorizontalAlignment = HorizontalAlignment.Center;
        content.Children.Add(AvatarPreview);
        content.Children.Add(new TextBlock
        {
            Text = "Your partner sees this with your next message.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        });
        content.Children.Add(new TextBlock { Text = "Your name", Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
        content.Children.Add(NameField);
        Content = content;
    }

    public void UpdateFromClient(string? name, string avatar)
    {
        AvatarPreview.Avatar = avatar;
        if (!IsNameDirty && NameField.FocusState == FocusState.Unfocused && NameField.Text != name)
        {
            updating = true;
            NameField.Text = name ?? "";
            updating = false;
        }
    }

    public void MarkNameSaved(string value)
    {
        if (NameField.Text == value)
            IsNameDirty = false;
    }

    private void OnNameTextChanged(object sender, TextChangedEventArgs e)
    {
        if (updating) return;
        IsNameDirty = true;
        NameChanged?.Invoke(NameField.Text);
    }
}
