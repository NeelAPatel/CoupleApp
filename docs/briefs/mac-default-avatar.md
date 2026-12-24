# Brief: app icon as the default avatar (Mac)

Work only in this worktree. Do not commit, switch branches, or touch `windows/` or anything in `shared/`. Keep the change small; system SwiftUI first. The Windows side and the protocol are already done: match `shared/protocol.md` ("Sender avatar") and the `emptyAvatarMessage` vector in `shared/testvectors.json`.

## Behaviour
- No emoji picked is the default. Remove `Client.defaultAvatar` (the kissing-face default).
- No emoji shows the app's no-plate two-stroke heart, `shared/icon/windows.svg` (the same art Windows uses; `NSImage` loads SVG). `macos/build-app.sh` copies it into `Contents/Resources`; load it from the bundle. Never the rounded-square app icon.
- The heart shows everywhere the avatar shows: panel bubbles (own and partner) and anything else in the panel, Settings (both profile circles and both editors), first-run About you, menu bar item (circle on or off, avatar-only badge, and the animation overlay, Heartbeat included), the animation previews in Settings, and notifications including the test one. "Hide partner name" still removes the face from notifications. Check every place an avatar is read, including `?? ""` and `?? "❤️"` fallbacks. The legacy value `"heart"` keeps its current handling.
- An existing saved emoji stays until removed.
- "Remove emoji" button on your profile editor and the partner profile editor. Shown only when an emoji is shown there. Takes effect on Save; Cancel discards it. On your profile it means no emoji. On the partner profile it means "app icon for them, on this computer only".
- "Their emoji" switch: follows the partner, including "no emoji". It must be enabled even when they have none (today disabled until they send one; fix the caption). Picking or removing turns it off; turning it on then off restores what was there before, including a removal.

## Values
- Message: `"avatar": ""` means the sender has no emoji; send it whenever none is set. On receive `""` clears the saved partner emoji; missing or invalid keeps the last one (never drop the message).
- Own: nil or `""` = none. Received `""` is stored as nil.
- Partner override: nil = follow theirs, `""` = app icon, emoji = that emoji. It must survive a save and reload as three distinct values.
- Old saved JSON must still load.

## Verify
- Add or update tests in `macos/Tests/CoupleCoreTests`: default is none, `""` vector opens and encodes, `""` clears the partner emoji, missing/invalid keeps it, override `""` vs nil (including reload), removing own emoji sends `""`, old saved emoji survives load, notification with none set and with the name hidden.
- `cd macos && swift test` and `swift build -c release` (use a cache path inside the folder, as `build-app.sh` does, plus `--disable-sandbox`). Do not launch the app, use the live relay, or touch the keychain or saved app data.

## Report
Write `docs/briefs/mac-default-avatar-report.md`, short: files changed, test and build results with counts, anything not done or unsure. Plain words, no personal paths or names.

## Follow-up (review of the first pass)
Do all of these, then update the report. Same limits as above.
1. Emoji sizes changed by mistake. Give `AvatarFace` a separate emoji font size and restore the old ones: `AvatarButton` `size * 0.5`, panel header 30 in its 44 frame (the face box there is 44, not 28), bubbles 17. The heart art keeps about 0.6 to 0.7 of the box. Remove the now dead `.font(...)` modifiers on those views.
2. Load the heart image once (a `static let` or a cached global), not on every draw.
3. Partner editor: when the switch starts on (following) and the user turns it off and saves, it must become a local override of what is shown now (their emoji, or `""`), not stay nil. `cancelPartnerProfileEdit` must set the switch the same way `beginProfileEdit` does. Replace the three-statement Remove closure with one `AppModel.removePartnerAvatar()` method; put a matching `removeOwnAvatar()` for symmetry, and format the two buttons as normal multi-line code.
4. Fix the indentation in `NotificationService.avatarAttachment` and split the long one-line `if/else` statements in `Animations.swift`.
5. Add the missing tests: the encrypted `emptyAvatarMessage` vector (open the box with the vector keys, as the existing avatar vector test does or could), `""` clearing a previously received emoji, missing/invalid keeping it, override `""` surviving reload, and removing your own emoji then sending `""`.
