# Mac notifications implementation report

## What changed

- Added profile-scoped notification preferences in Settings after Messages: Notifications, Sound, Hide message, Hide partner name, Full quiet, Open Mac settings, and Send test notification.
- Added native `UserNotifications` delivery. Permission is requested only after Notifications is switched on or the test button is pressed. Foreground delivery shows a banner/list and uses the selected sound setting; clicking a notification opens the panel.
- New partner messages notify once by message ID. The first app snapshot is treated as the existing-message baseline, so restarting does not notify again for a message already on screen. New messages replace the previous notification; opening the panel, clearing/auto-clearing a message, unlinking, turning notifications off, or enabling Full quiet removes it.
- Added a pure notification-content decision function with tests for default-off, privacy switches, avatar visibility, sound, and Full quiet.
- Full quiet keeps only the partner avatar in the menu bar and adds a small heart while a message is present.
- `build-app.sh` creates a heart `.icns` in the app bundle and sets `CFBundleIconFile`.
- Updated the Notifications section in `docs/plan.md` with Mac/Windows defaults and Hide partner name.

## Build and test results

- `swift build --disable-sandbox --cache-path .cache/swiftpm --build-path .cache/build` — passed.
- `swift test --disable-sandbox --cache-path .cache/swiftpm --build-path .cache/build` — 22 passed, 0 failed, 1 skipped. The skipped test needs `COUPLE_RELAY_TEST`.
- `sh build-app.sh` — passed. The app bundle and generated `.icns` were created; the bundle signature verification passed. This build used the script's ad-hoc signing fallback.
- The macOS notification permission flow had already been proven on this Mac as recorded in the brief. This new app build was not launched or clicked.

## Unchecked

- The new app build's permission prompt, live message delivery, foreground display, and click-to-open behavior were not exercised because the brief says not to run or click the app.
- Lock-screen presentation remains controlled by macOS and was not checked in System Settings.
- Windows notification behavior was not changed or checked.
