# Copy and Refresh button animations (pairing code screen)

Both buttons do the same thing on both apps: the icon swaps to a checkmark, then swaps back.

## Behaviour (Windows must match)

- Icons: Fluent UI System Icons, Regular, 16 px: `Copy`, `ArrowClockwise`, `Checkmark`.
- Copy trigger: the click. Refresh trigger: the new code arriving after a Refresh click (not on the click, and not when the code renews itself on expiry), so a failed refresh shows no checkmark.
- Swap: the old icon scales from 1 to 0.5 and fades out while the new one scales from 0.5 to 1 and fades in. 0.2 s, ease in-out. The same in reverse.
- The checkmark stays 1.5 s. Triggering again restarts the timer.
- While it shows: the tooltip and accessibility name read "Copied" or "Code refreshed", the same text shows as the small caption in the button row, and screen readers announce it. If both buttons show a checkmark, the caption shows the latest.
- Refresh no longer spins.
- Reduce Motion (Windows: animations off): swap the icons with no scale or fade.

## Mac

SwiftUI `.transition` only, no added library. Icons are the SVG files in `shared/icon/fluent/` (MIT licence alongside), copied into the app by `macos/build-app.sh` and drawn as template images so they follow the text colour.

## Windows (not done yet)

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
