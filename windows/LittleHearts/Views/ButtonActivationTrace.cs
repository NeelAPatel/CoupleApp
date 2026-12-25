using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace LittleHearts.Views;

// Capture handled input too: Button handles these events as part of activation.
internal sealed class ButtonActivationTrace
{
    private string input = "none";
    private long timestamp;

    public ButtonActivationTrace(Button button)
    {
        button.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => Record("pointer")), true);
        button.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, args) =>
        {
            if (args.Key == VirtualKey.Enter)
                Record("Enter");
            else if (args.Key == VirtualKey.Space)
                Record("Space");
        }), true);
    }

    private void Record(string value)
    {
        input = value;
        timestamp = Environment.TickCount64;
    }

    public string Consume()
    {
        var result = Environment.TickCount64 - timestamp <= 2000 ? input : "none";
        input = "none";
        return result;
    }
}
