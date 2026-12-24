using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

public sealed class AvatarPickerView : UserControl
{
    private readonly AvatarEditor preview = new(104);
    public static bool EmojiPanelOpen { get; set; }
    private readonly TextBox input = new() { Opacity = 0, Width = 1, Height = 1, Padding = new Thickness(0) };
    public event Action<string>? AvatarSelected;

    public void SetCurrentAvatar(string avatar) => preview.Avatar = avatar;

    public AvatarPickerView(string currentAvatar, bool showHeader = true)
    {
        SetCurrentAvatar(currentAvatar);
        var root = new StackPanel { Spacing = 8 };
        root.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(preview);
        root.Children.Add(new TextBlock { Text = "Click to change emoji", HorizontalAlignment = HorizontalAlignment.Center });
        root.Children.Add(input);
        preview.Target = "emoji";
        foreach (var child in ((Grid)preview.Content).Children.OfType<Button>())
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(child, "Change emoji");
        var pendingClicks = 0;
        void ScheduleSend()
        {
            var timer = input.DispatcherQueue.CreateTimer();
            // Let focus settle before opening the Windows emoji picker.
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.IsRepeating = false;
            timer.Tick += (_, _) =>
            {
                var events = new[]
                {
                    new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_LWIN } } },
                    new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_OEM_PERIOD } } },
                    new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_OEM_PERIOD, dwFlags = KEYEVENTF_KEYUP } } },
                    new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_LWIN, dwFlags = KEYEVENTF_KEYUP } } },
                };
                SendInput((uint)events.Length, events, Marshal.SizeOf<INPUT>());
            };
            timer.Start();
        }
        input.GotFocus += (_, _) =>
        {
            while (pendingClicks > 0)
            {
                pendingClicks--;
                ScheduleSend();
            }
        };
        preview.Clicked += () =>
        {
            EmojiPanelOpen = true;
            var alreadyFocused = input.FocusState != FocusState.Unfocused;
            if (!alreadyFocused) pendingClicks++;
            input.Focus(FocusState.Programmatic);
            if (alreadyFocused) ScheduleSend();
        };
        input.TextChanged += (_, _) =>
        {
            var text = input.Text;
            if (string.IsNullOrEmpty(text)) return;
            var element = StringInfo.GetNextTextElement(text);
            input.Text = "";
            var rune = Rune.GetRuneAt(element, 0);
            var category = Rune.GetUnicodeCategory(rune);
            bool emoji = category == UnicodeCategory.OtherSymbol ||
                (element.Contains('\u20e3') && (char.IsAsciiDigit(element[0]) || element[0] is '#' or '*')) ||
                rune.Value is >= 0x1F1E6 and <= 0x1F1FF;
            if (!emoji) return;
            if (EmojiPanelOpen)
            {
                var timer = input.DispatcherQueue.CreateTimer();
                // Close the emoji picker after the selection has been processed.
                timer.Interval = TimeSpan.FromMilliseconds(100);
                timer.IsRepeating = false;
                timer.Tick += (_, _) =>
                {
                    var events = new[]
                    {
                        new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_ESCAPE } } },
                        new INPUT { type = INPUT_KEYBOARD, U = new INPUTUNION { ki = new KEYBDINPUT { wVk = VK_ESCAPE, dwFlags = KEYEVENTF_KEYUP } } },
                    };
                    SendInput((uint)events.Length, events, Marshal.SizeOf<INPUT>());
                };
                timer.Start();
            }
            EmojiPanelOpen = false;
            preview.Avatar = element;
            AvatarSelected?.Invoke(element);
        };
        Content = root;
    }

    private const uint INPUT_KEYBOARD = 1;
    private const ushort VK_ESCAPE = 0x1B;
    private const ushort VK_LWIN = 0x5B;
    private const ushort VK_OEM_PERIOD = 0xBE;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION U;
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }
}
