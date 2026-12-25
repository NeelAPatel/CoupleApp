# 1.0.3 keep pairing across reinstall: Mac brief

Edit only `macos/`. Do not edit README.md, `windows/`, `server/`, `shared/` or VERSION. Do not commit. Keep the code small; no embellishments. Use system SwiftUI first, AppKit only where needed. Never contact the live relay, never deploy, and never touch the installed app or its data (tests use temp folders). The repo is public: no personal details.

Read `CLAUDE.md`, then `macos/Sources` (start with `AppDelegate.uninstallLittleHearts`, `SettingsView.swift` "Uninstall", `CoupleCore/LocalDataCleanup.swift`, `Storage.swift`, `Client.swift` init, unlink and the handling of a server "unlinked").

## 1. Uninstall dialog
Title `Uninstall Little Hearts?`, a checkbox `Keep pairing for reinstall` (checked by default, every time it opens), Cancel, and a destructive `Move to Trash`. A SwiftUI sheet is fine if the alert cannot hold a checkbox whose text changes.

Checked text:
> These stay on this computer: your pairing keys, your name and picture, and your settings. Messages and your partner's name and picture are erased. Reinstall within 30 days to stay linked.

followed by `Files left:` and the real paths of this build (`~`-abbreviated): `secrets.json` and `state.json` in the profile folder under Application Support, and `~/Library/Preferences/<bundle id>.plist`. In a release build these are `~/Library/Application Support/io.github.neelapatel.littlehearts/default/...`.

Unchecked text:
> Unlinks your partner and erases everything Little Hearts saved on this computer.

## 2. Checked (keep)
Do not unlink or tell the server anything that ends the pair. Stop the client first so nothing rewrites data afterwards (including on quit).
- Rewrite `state.json` keeping only: own name and picture, About-you completion, settings (theme, auto-clear, recent emoji), support ID, pairing flags, and non-personal message IDs/timestamps needed against replay. Remove received, sent, last-sent and pending messages, partner name, picture, nickname, chosen partner avatar and `partnerProfileAt` (so the server's stored partner profile is accepted again).
- Keep in `secrets.json` what is needed to stay linked. Keep the preferences plist, but remove any partner or message data found in it.
- Delete everything else the app saved: logs, debug traces, caches, notification images, temp files, other profile folders, saved window state, legacy keychain items. Clear notifications, unregister the login item and move the app to the Trash, as today.

## 3. Unchecked
Today's behaviour (unlink, wipe all). If the unlink could not reach the server, still wipe, and before the app exits show an alert saying the partner may stay linked for up to 30 days.

## 4. Starting with existing data (reinstall, older or newer version)
- Kept data reconnects by itself. If the server says the pair is gone (partner unlinked, or 30 days passed), wipe and start fresh. Check the existing code really does this for both cases (see `server/` for what it sends) and fix it if not.
- An unknown or invalid settings value (for example a theme added by a newer version) falls back to its default and must not discard the rest.
- Data that can be read but not decoded (corrupt `state.json`, `secrets.json` or stored credentials) starts fresh instead of the current `fatalError` in `AppDelegate`.
- A read or permission error must never wipe or overwrite anything. Instead of crashing, show an alert and quit, leaving the files as they are.

## 5. Tests
Add focused tests in `macos/Tests/CoupleCoreTests`: keep cleanup (what stays, what goes), wipe cleanup, unknown settings, corrupt data, read error, and server-says-gone. Put the logic in `CoupleCore` so it is testable. Add a local-relay integration test for keep then reload reconnecting, following `IntegrationTests.swift` (env `COUPLE_RELAY_TEST`); it may only skip inside your sandbox.

Run `swift test` in `macos/` (use `--disable-sandbox` and cache paths under `macos/.cache`, as `build-app.sh` does). Finish all items before stopping.

## Report
Write `docs/briefs/keep-pairing-mac-report.md`, short: what changed, test results with counts, what was not checked, anything in the spec you could not meet.
