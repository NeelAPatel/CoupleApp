# Windows feedback, stage 3: what stage 1 left

Work only in `windows/`. Do not commit or launch. Built-in WinUI first.

1. `Views/PairingView.xaml`: the expiry line has two nested clock icons; keep one. Order the bottom-left icon buttons Copy, then Refresh (as on the Mac).
2. `Views/CodeEntry`: the drawn caret in the active cell does not blink. Blink it at the system caret blink time (`GetCaretBlinkTime`; steady when blinking is off or returns INFINITE). Only blink while focused; restart solid on each keystroke or move.
3. `Views/PairedView`: the received message's dismiss button must be hidden until the pointer is over the message or the button has keyboard focus, then fade in, and fade out again. Built-in transitions (`OpacityTransition`); skip the fade when system animations are off. Hidden must not mean unreachable by keyboard, and it must not be clickable by accident while invisible to a mouse user.

Check: `dotnet build windows/LittleHearts/LittleHearts.csproj`. Report in a few lines.
