using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class AboutYouView : UserControl
{
    private readonly TextBox name = new() { PlaceholderText = "Your name" };
    private readonly AvatarPickerView avatarEditor;
    private readonly TextBlock error = new() { Text = "Could not save. Please try again.", TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };

    public event Action? Skipped;
    public event Action? Continued;
    public string OwnName
    {
        get => name.Text; set => name.Text = value;
    }
    private string avatar = "";
    public string Avatar
    {
        get => avatar; set
        {
            avatar = value;
            avatarEditor.SetCurrentAvatar(value);
        }
    }

    public AboutYouView(string? initialName, string initialAvatar, string skipName)
    {
        avatarEditor = new AvatarPickerView(initialAvatar);
        avatarEditor.AvatarSelected += value => Avatar = value;
        var root = new StackPanel { Spacing = 14 };
        root.Children.Add(new TextBlock { Text = "About you", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        root.Children.Add(new TextBlock { Text = "Your partner sees this with your next message.", TextWrapping = TextWrapping.Wrap });
        avatarEditor.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(avatarEditor);
        name.Text = initialName ?? "";
        NameInput.Configure(name);
        root.Children.Add(name);
        root.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var skip = new Button { Content = "Skip" };
        skip.Click += (_, _) => Skipped?.Invoke();
        actions.Children.Add(skip);
        var proceed = new Button { Content = "Continue", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        proceed.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
        name.TextChanged += (_, _) => proceed.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
        proceed.Click += (_, _) => Continued?.Invoke();
        actions.Children.Add(proceed);
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var captionText = $"Skip will use {skipName}";
        var caption = new TextBlock { Text = captionText, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = VerticalAlignment.Center, Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"] };
        ToolTipService.SetToolTip(caption, captionText);
        row.Children.Add(caption);
        Grid.SetColumn(actions, 1);
        row.Children.Add(actions);
        root.Children.Add(row);
        Content = root;
        Avatar = initialAvatar;
    }

    public void ShowError() => error.Visibility = Visibility.Visible;
}
