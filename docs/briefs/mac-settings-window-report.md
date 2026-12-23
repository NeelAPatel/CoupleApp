# Mac settings window report

## Files changed

- `macos/Sources/CoupleApp/AppDelegate.swift` — reusable settings window, menu commands, and menu bar text behavior.
- `macos/Sources/CoupleApp/AppModel.swift` — settings drafts, partner override switches, and width preference.
- `macos/Sources/CoupleApp/SettingsView.swift` — grouped settings form and profile pages.
- `macos/Sources/CoupleApp/SystemEmojiPicker.swift` — hidden AppKit text receiver for the system Character Viewer.
- `macos/Sources/CoupleApp/PairingViews.swift`, `PairedView.swift`, `PanelRootView.swift`, `AppStyle.swift` — route settings to the window and keep first-run profile setup.
- Removed `macos/Sources/CoupleApp/EmojiPickerView.swift` and its in-app emoji grid.
- `macos/Sources/CoupleCore/Client.swift` and `macos/Tests/CoupleCoreTests/ClientTests.swift` — expose and check the partner's last received profile values.

## Verification

- `swift build --disable-sandbox` — passed using temporary SwiftPM and module cache paths.
- `swift test --disable-sandbox` — passed: 19 tests, 0 failures; the opt-in relay integration test was skipped because `COUPLE_RELAY_TEST` was unset.
- `git diff --check` — passed.
- The app was not launched.

## Check by hand

- Open Settings from the popover, status item menu, and Cmd-comma; confirm each brings the same window forward with Show in Dock on and off.
- Check Character Viewer selection on first-run, Your profile, and Edit partner.
- Check partner name and emoji switches independently, including manual edits, toggle-off restore, Back, and Cancel.
- Check no-message menu bar state, message truncation at both width limits, unlink confirmation, Pairing ID copy, and Send log.
