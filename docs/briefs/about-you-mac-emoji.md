# Brief: Mac emoji panel, one click and next to the avatar (branch about-you)

Mac side only (`macos/`). Do not touch `windows/`, `server/` or `shared/`. Do not commit, switch branch or push. Documented AppKit/SwiftUI APIs only: no private API, no posted events, no custom picker (Neel decided to keep the system emoji panel). Keep the change small.

The code is `macos/Sources/CoupleApp/SystemEmojiPicker.swift`, used by `NamePartnerView` (PairingViews.swift) and the profile pages in SettingsView.swift. Popover and window handling is in AppDelegate.swift.

## Neel's report
1. The first time About you shows, it takes two clicks before the emoji panel opens; later it works. One click must work the first time, including right after the menu bar popover opens. Same for every avatar picker.
2. The panel opens far from the avatar (bottom left of the screen). It must open next to the avatar.
3. The panel does not close after a pick.

## Hints (verify, don't assume)
- `orderFrontCharacterPalette` positions from the first responder's `NSTextInputClient.firstRect(forCharacterRange:actualRange:)`. Bottom left suggests a zero rect: the receiver is a zero-frame, clipped, nearly transparent NSTextView. Overriding `firstRect` to return the avatar's rect in screen coordinates, and giving the view a real size behind the button, is the likely fix.
- First click: check `inputView` being nil (set asynchronously), the window not yet key or app not yet active, and the input context not yet activated when the palette is ordered front in the same run-loop turn as `makeFirstResponder`. Find the real cause; `inputContext?.activate()` and a next-turn call are documented options.
- Closing: only try a documented way. With a proper insertion point macOS may show the compact popover that closes itself. If nothing documented works, leave it and say so.

## Done
`swift test` in `macos/` passes and `LITTLEHEARTS_TEST_BUILD=1 sh macos/build-app.sh` builds. Report per item: root cause, change, what you verified and what you could not. Do not claim on-screen behaviour you did not see.

## Result (checked on screen with a paired-state copy of the app)
- First click: better, not reliable. With `inputContext?.activate()` the first click opened the panel
  in 3 of 5 scripted launches; a mouse pick in that panel arrived.
- Position: unchanged. Giving the receiver a real rect or a next-turn call opens the compact panel
  beside the avatar, which closes after a pick, but macOS then drops mouse picks in our menu bar
  app (keyboard picks arrive; a plain 10-line accessory app fails the same way, a regular one works).
  Switching to `.regular` while picking did not fix it inside this app.
- Close after pick: unchanged. The floating panel has no documented close call.
