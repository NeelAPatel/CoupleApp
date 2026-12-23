# Brief: Mac motion, return to main, avatar Save, scroll memory (`macos/` only)

SwiftUI first, AppKit where needed, native macOS behaviour. Do not add slide or clip transitions (they looked like blinds and were removed). Do not restyle anything else.

1. **Screen changes morph.** The popover must visibly stretch and shrink between screens (main to Settings, Settings to avatar picker, and back). Today `sizingOptions = [.preferredContentSize]` makes it jump. Set `sizingOptions = []`, measure the SwiftUI content's ideal height (`onGeometryChange`, width 360, content pinned to the top so it is never centred or squeezed while the window moves) and assign `popover.contentSize`, which `NSPopover` animates while shown. Set the right size before `show` too. The new screen fades in (opacity only, on appear; the old one goes at once, so the two never stack). Never a zero or clipped panel; the Settings form keeps its 570 cap.
2. **Theme change crossfades.** When Light/Dark/System changes with the panel open, crossfade (for example a `CATransition` fade on the popover window's frame view layer before setting the appearance).
3. **Back to main after closing.** If the panel is closed while on Settings, Edit partner or the avatar picker and not reopened within 2 seconds, the screen returns to the main one (paired, or first run). Reopening within 2 seconds keeps the screen. Pairing screens are untouched.
4. **Avatar picker has Save.** Clicking an emoji (or "Use emoji" for a typed one) only selects it: highlight it and show it large in the header. Save (main button, right) applies it and goes back; Cancel / back chevron discard. Save disabled until something differs from the current avatar.
5. **Remember scroll.** Settings keeps its scroll position when you leave and come back (to the picker or edit screen, or after closing the panel); the avatar picker keeps its category and scroll position. Keep these in `AppModel` (memory only).

Done: `bash macos/build-app.sh` passes and `swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos` passes with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Do not commit. Report in under 15 lines.
