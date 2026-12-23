using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class AboutYouView : UserControl
{
    private readonly TextBox name = new() { PlaceholderText = "Your name" };
    private readonly AvatarEditor avatarEditor = new(104);
    private readonly TextBlock error = new() { Text = "Could not save. Please try again.", TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };

    public event Action? AvatarRequested;
    public event Action? Skipped;
    public event Action? Continued;
    public string OwnName { get => name.Text; set => name.Text = value; }
    public string Avatar { get => avatarEditor.Avatar; set => avatarEditor.Avatar = value; }
    public UIElement AvatarAnimationElement => avatarEditor.AnimationElement;

    public AboutYouView(string? initialName, string initialAvatar)
    {
        var root = new StackPanel { Spacing = 14 };
        root.Children.Add(new TextBlock { Text = "About you", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        root.Children.Add(new TextBlock { Text = "Your partner sees this with your next message.", TextWrapping = TextWrapping.Wrap });
        avatarEditor.HorizontalAlignment = HorizontalAlignment.Center;
        avatarEditor.Clicked += () => AvatarRequested?.Invoke();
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
        proceed.Click += (_, _) => Continued?.Invoke();
        actions.Children.Add(proceed);
        root.Children.Add(actions);
        Content = root;
        Avatar = initialAvatar;
    }

    public void ShowError() => error.Visibility = Visibility.Visible;
}
