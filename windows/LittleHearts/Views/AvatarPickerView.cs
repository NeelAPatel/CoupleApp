using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class AvatarPickerView : UserControl
{
    private readonly AvatarEditor preview = new(104);
    public static bool EmojiPanelOpen { get; set; }
    private readonly TextBox input = new() { Width = 150, PlaceholderText = "Choose an emoji", Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center };
    public event Action<string>? AvatarSelected;

    public void SetCurrentAvatar(string avatar) => preview.Avatar = avatar;

    public AvatarPickerView(string currentAvatar, bool showHeader = true)
    {
        input.GotFocus += (_, _) => EmojiDebugLog.Write("AvatarPicker GotFocus");
        input.LostFocus += (_, _) => EmojiDebugLog.Write($"AvatarPicker LostFocus focusedElement={Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(XamlRoot)?.GetType().Name ?? "none"}");
        SetCurrentAvatar(currentAvatar);
        var root = new StackPanel { Spacing = 8 };
        root.HorizontalAlignment = HorizontalAlignment.Center;
        var anchor = new Grid();
        anchor.Children.Add(preview);
        root.Children.Add(anchor);
        root.Children.Add(input);
        root.Children.Add(new TextBlock { Text = "Click to change emoji", HorizontalAlignment = HorizontalAlignment.Center });
        preview.Target = "emoji";
        foreach (var child in ((Grid)preview.Content).Children.OfType<Button>())
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(child, "Change emoji");
        preview.Clicked += () =>
        {
            input.Visibility = Visibility.Visible;
            var focused = input.Focus(FocusState.Programmatic);
            EmojiDebugLog.Write($"AvatarPicker focus={focused}");
            input.DispatcherQueue.TryEnqueue(() =>
            {
                // The documented emoji panel; it opens above this input's caret.
                EmojiPanelOpen = Windows.UI.ViewManagement.Core.CoreInputView.GetForCurrentView()
                    .TryShow(Windows.UI.ViewManagement.Core.CoreInputViewKind.Emoji);
                EmojiDebugLog.Write($"AvatarPicker show={EmojiPanelOpen} focused={input.FocusState != FocusState.Unfocused}");
            });
        };
        input.TextChanged += (_, _) =>
        {
            var text = input.Text;
            EmojiDebugLog.Write($"AvatarPicker TextChanged length={text.Length}");
            if (string.IsNullOrEmpty(text)) return;
            var element = StringInfo.GetNextTextElement(text);
            input.Text = "";
            var rune = Rune.GetRuneAt(element, 0);
            var category = Rune.GetUnicodeCategory(rune);
            bool emoji = category == UnicodeCategory.OtherSymbol ||
                (element.Contains('\u20e3') && (char.IsAsciiDigit(element[0]) || element[0] is '#' or '*')) ||
                rune.Value is >= 0x1F1E6 and <= 0x1F1FF;
            if (!emoji) return;
            EmojiPanelOpen = false;
            input.Visibility = Visibility.Collapsed;
            preview.Avatar = element;
            AvatarSelected?.Invoke(element);
        };
        Content = root;
    }

}
