# Copy and Refresh button animations (pairing code screen)

Copy swaps to a checkmark, then swaps back. Refresh spins. Both apps.

## Behaviour (current, both apps)

- Icons: Fluent UI System Icons, Regular, 16 px: `Copy`, `ArrowClockwise`, `Checkmark`.
- Copy: on click, the icon scales from 1 to 0.5 and fades out while the checkmark scales from 0.5 to 1 and fades in. 0.2 s, ease in-out. It stays 1.5 s, then swaps back. Clicking again restarts the timer. Tooltip, accessibility name and caption read "Copied".
- Refresh: never a checkmark. On click, `ArrowClockwise` rotates clockwise about its centre, one smooth turn at a time, repeating while waiting for the new code. It always finishes at least one full turn and stops upright. A failed refresh just stops the spin (at the end of the turn). No spin when the code renews itself on expiry.
- When the new code arrives after a Refresh click: tooltip, accessibility name and caption read "Code refreshed" for 1.5 s, and screen readers announce it. The caption shows whichever message is latest.
- Reduce Motion (Windows: animations off): no spin, and Copy swaps with no scale or fade.

The Mac still shows a checkmark for Refresh; change it to match. The Codex tasks below are the earlier round.

## Mac

SwiftUI `.transition` only, no added library. Icons are the SVG files in `shared/icon/fluent/` (MIT licence alongside), copied into the app by `macos/build-app.sh` and drawn as template images so they follow the text colour.

## Windows

`FluentIcons.WinUI` already has the three icons. Use WinUI's own composition or storyboard animations. No added library.

## Why no morph library

A true shape morph on both would need Lottie (plus Win2D on Windows) and hand-made animation files for each icon. A scale and fade swap gives the same look on both with nothing added.

## Task for Codex (Mac only)

Change only `macos/Sources/CoupleApp/` (and `AppStyle.swift` if a shared view belongs there) and `macos/build-app.sh`.

1. `build-app.sh`: copy `../shared/icon/fluent/*.svg` and its `LICENSE` (as `FluentIcons-LICENSE`) into `Contents/Resources`, before signing.
2. One small view that shows a named icon from `Bundle.main` as a 16x16 template `NSImage`, and one that does the swap to the checkmark with the transition above. Use it for both buttons in `YourCodeView`. Keep the 30x30 button frame, `SoftButtonStyle`, identifiers `copyCode` and `refreshCode`, and disabled states.
3. Replace the current SF Symbol replace and rotate effects and the Reduce Motion special case for Refresh with the behaviour above. Keep `AppModel.refreshPairing` working as it does now.
4. Do not change anything else.

Run `swift build --disable-sandbox --package-path macos` with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Do not commit, launch the app or write a report file. Reply with a few lines on what changed.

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
