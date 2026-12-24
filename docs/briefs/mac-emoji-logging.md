# Brief: Mac avatar/emoji panel, opt-in diagnostic logging (branch about-you)

Mac side only. Do not touch `windows/`, `server/`, `shared/`. Do not commit, switch branch, push, or launch the app.

## Why
Faults in the About you avatar (`macos/Sources/CoupleApp/SystemEmojiPicker.swift`; popover in AppDelegate.swift):
1. The first click often does not open the emoji panel.
2. The panel opens far from the avatar.
3. It does not close after a pick.
The next step is evidence, not a fix. **Add logging only; no behaviour change.**

## Logging
- On only when the environment has `LITTLEHEARTS_DEBUG=1`; otherwise no work at all (no observers, no timers, no file). `macos/run-test.sh` passes the variable through with `open --env` when set.
- Append lines to `debug.log` in the profile's Application Support folder (the folder Storage uses for this profile). One line per event: wall time with milliseconds, event, key=value fields.
- Never log message text, names, the picked characters, pairing codes or keys. Log counts and booleans only.

Events:
- Avatar button action: state before, after `activate`, after `makeKey`, after `makeFirstResponder` (with its result), after `inputContext.activate()`, after `orderFrontCharacterPalette`. State = NSApp.isActive, window isKeyWindow/level, firstResponder class, whether `NSTextInputContext.current` is the receiver's inputContext. Also log the early return when the view or window is missing.
- Snapshots at +50, 100, 300, 600, 1000, 2000 ms after the click: the same state, plus every on-screen window (CGWindowListCopyWindowInfo, no titles) that was not on screen at the click: owner name, window number, layer, bounds. Also list any window whose owner name contains "Character" or "Emoji" even if it was there before. This is how we see whether the panel appeared, where, and at what level.
- Receiver: becomeFirstResponder, resignFirstResponder, insertText (length and isEmoji, accepted or rejected), `firstRect(forCharacterRange:actualRange:)` (call super; log range and rect returned), and the receiver's frame in screen coordinates at click time.
- App did become/resign active; window did become/resign key (window class); popover will/did close; a click on a dismiss cover window; local left-mouse-down events (window class and screen point).

Keep it in one small file (for example `DebugTrace.swift`) with one-line calls elsewhere.

## Done
`cd macos && swift test` passes and `LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh` builds. Report briefly in `docs/briefs/mac-emoji-logging-report.md`: what is logged, the log path, the exact command to turn it on, and anything you could not do.
