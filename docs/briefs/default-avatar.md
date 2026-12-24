# Brief: app icon as the default avatar (Windows)

Work only in this worktree (branch `default-avatar`). Do not commit, switch branches, or touch `macos/`, `windows/widbar/` or any icon image file under `shared/icon/`. Keep the change small; use native WinUI controls.

## Behaviour
- No emoji picked (new install): show the app icon without a plate (`shared/icon/windows-256.png`, already copied to the app output by the csproj). No default emoji any more (today `😇`).
- An existing saved emoji stays until removed.
- No emoji shows the icon everywhere the avatar shows: panel (header and message bubbles, own and partner), Settings window, profile editors, first-run About you, avatar picker preview, notifications including the test one. "Hide partner name" still hides the face in notifications.
- "Remove emoji" button on your profile editor and on the partner profile editor. Shown only when an emoji is set. Applied on Save, like other edits there. On the partner profile it means "show the app icon for them on this computer only".
- "Their emoji" switch on: follows the partner, including "no emoji". It must be usable when they have none (today it is disabled until they send one; adjust the card description to suit).
- First run: starts on the app icon; picking an emoji is optional.

## Message format (`shared/protocol.md`, stays v1)
- `"avatar": ""` means the sender has no emoji. Send it whenever none is set.
- On receive: `""` clears the saved partner emoji. Missing or invalid keeps the last one.
- Older builds treat `""` as invalid: the message still shows and the old emoji stays.
- Update protocol.md and add a test vector with `"avatar":""` to `shared/testvectors.json` (generate a real box with the existing keys, a new id and nonce; do not change existing vectors; the Mac app reads this file too, so keep the same shape as `avatarMessage`).

## Storage
- Own: null or `""` = none. `AppSettings.Avatar` default `"😇"` becomes `""`.
- Partner received: `""` is stored as null.
- Partner override: null = follow theirs, `""` = app icon, emoji = that emoji.

## Code pointers
`windows/LittleHearts.Core/`: Preferences.cs, Crypto.cs (Seal rejects `""` today; receive must tell `""` apart from missing/invalid), CoupleClient.cs (`DefaultAvatar`, `SetProfileAsync`, `CompleteAboutYouAsync`, `UpdateSettings` validation, receive path around line 592).
`windows/LittleHearts/`: Views/AvatarEditor.cs, AvatarPickerView.cs, PairedView.xaml(.cs), SettingsProfileEditor.cs, AboutYouView.cs, SettingsWindow.xaml.cs, Pages/, NotificationService.cs.
Check every place that reads an avatar, including storage round trips (saved JSON must load old and new data).

## Verify
- Add or update tests for: default is empty, seal/open of `""`, `""` clears the partner emoji, missing/invalid keeps it, override `""` vs null, old saved emoji survives load, notification avatar with none set.
- Run `dotnet test windows/LittleHearts.Core.Tests` and build `windows/LittleHearts`. Do not run the app against the live relay or touch its saved data under AppData.

## Report
Write `docs/briefs/default-avatar-report.md`, short: what changed (files), test and build results with counts, anything not done or unsure. Plain words, no personal paths or names.
