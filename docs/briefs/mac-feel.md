# Brief: Mac feel and polish (`macos/` only)

SwiftUI first, AppKit only where needed, native macOS behaviour, macOS 26. Every motion must honour Reduce Motion (fade or nothing instead). Keep changes small; do not restyle what is not listed.

1. **Esc**: with the panel open, if a text field or the code boxes have keyboard focus, Esc only drops focus; with nothing focused, Esc closes the panel. A marked-text (input method) composition keeps its own Esc.
2. **Code entry** (`EnterCodeView`): besides the accent border, show a blinking caret in the active cell (steady with Reduce Motion).
3. **Dock**: Settings toggle "Show in Dock" (default off), saved per profile like `menuBarIconOnly`, applied at launch and on change (`NSApp.setActivationPolicy`). Clicking the Dock icon opens the panel. Changing the toggle must not leave the panel stuck or the cover windows behind.
4. **Panel background**: Settings picker "Panel background": Translucent, Balanced (default, today's 0.85 window-background overlay), Solid. Saved per profile. Keep text readable in each.
5. **View changes**: the new screen slides in from the right going deeper and from the left going back, the old one fades out; overlap them (ZStack) so they never stack and double the height; clip to the panel. The popover's resize is animated and ends at exactly the new screen's size (check settings -> edit name -> back, and emoji picker -> back).
6. **Send**: our new bubble rises from the composer and settles with a soft spring; the send arrow gives a small symbol effect. A received message keeps arriving from the partner's side.
7. **Hover and press**: the plain buttons (emoji grid cells, avatars, icon buttons) get a soft hover background and a slight press scale, from one shared ButtonStyle. Leave glass buttons native.

Done: `bash macos/build-app.sh` passes and `swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos` passes with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Do not commit. Report in under 15 lines, including anything you could not do.
