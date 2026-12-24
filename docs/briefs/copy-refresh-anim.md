# Copy and Refresh button animations (pairing code screen)

Copy swaps to a checkmark, then swaps back. Refresh spins. The Mac keeps its own SF Symbol animations, with only the timing changed (2026-12-24): swap and spin at 1.25x, Copy checkmark 1 s.

## Behaviour (Windows)

- Icons: Fluent UI System Icons, Regular, 16 px: `Copy`, `ArrowClockwise`, `Checkmark`.
- Copy: on click, the icon scales from 1 to 0.5 and fades out while the checkmark scales from 0.5 to 1 and fades in. 167 ms (Fluent fast), ease in-out. It stays 1 s, then swaps back. Clicking again restarts the timer. Tooltip, accessibility name and caption read "Copied".
- Refresh: never a checkmark. On click, `ArrowClockwise` rotates clockwise about its centre, one turn at a time, each eased in and out (cubic bezier 0.8,0,0.2,1, 0.85 s), repeating while waiting for the new code. It always finishes at least one full turn and stops upright. A failed refresh just stops the spin (at the end of the turn). No spin when the code renews itself on expiry.
- When the new code arrives after a Refresh click: tooltip, accessibility name and caption read "Code refreshed" for 1.5 s, and screen readers announce it. The caption shows whichever message is latest.
- Reduce Motion (Windows: animations off): no spin, and Copy swaps with no scale or fade.

The Codex tasks below are the earlier round.

## Windows

`FluentIcons.WinUI` already has the three icons. Use WinUI's own composition or storyboard animations. No added library.

## Task for Codex (Windows only)

Implement "Behaviour" above on Windows. Change only `windows/LittleHearts/Views/PairingView.xaml` and `.xaml.cs`.

- Icons: the existing `ic:FluentIcon` (Copy, ArrowClockwise, Checkmark; Regular; 16). Both buttons share one swap helper or small control.
- Animation: built-in WinUI only (composition implicit / keyframe animations or a storyboard), scale 1 to 0.5 with opacity, 0.2 s, ease in-out, scaled about the icon centre. No custom drawing, no new package. Do not drive one property from two animations at once (that has thrown here before).
- `Windows.UI.ViewManagement.UISettings().AnimationsEnabled` false: swap with no scale or fade.
- Refresh checkmark: only when a new non-null code arrives after a Refresh click (`CreateAsync` sets `Code` to null first). Not on automatic renewal at expiry. Clear the pending flag on failure (exception or client error).
- Caption: small secondary text in the empty `*` column of the button row. Announce it to screen readers (UI Automation notification event). Cancel/unload or leaving this screen resets both icons, caption, timers and the pending flag.
- Copy shows the checkmark only if the clipboard write did not throw.
- Keep button styles, sizes and enabled states.

Run `dotnet build windows/LittleHearts`. Do not commit, launch the app or write a report file. Reply with a few lines on what changed.
