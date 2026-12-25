# Keep pairing across reinstall (Windows, 1.0.3)

Read CLAUDE.md and docs/plan.md. Change `windows/`, `README.md` and nothing else. Keep it small; prefer standard Inno Setup / Windows behaviour and light code.

## Spec
1. `windows/installer/LittleHearts.iss`: before uninstalling, one dialog titled "Uninstall Little Hearts?" with a checkbox "Keep pairing for reinstall" (checked by default), Uninstall and Cancel. Fluent wording and layout, DPI safe. The person must see only this one confirmation, not Inno's stock "Are you sure" as well. One approach: after install set the uninstall registry `UninstallString` to add `/SILENT /ASK` (leave `QuietUninstallString` alone), and show the dialog only when `/ASK` is present or the run is not silent. A silent uninstall shows nothing and keeps.
2. Dialog text, checked: "These stay on this computer: your pairing keys, your name and picture, and your settings. Messages and your partner's name and picture are erased. Reinstall within 30 days to stay linked." then "Files left:" and `%LOCALAPPDATA%\LittleHearts\default\state.dat`. Unchecked: "Unlinks your partner and erases everything Little Hearts saved on this computer." The text follows the checkbox.
3. Checked: do not unlink. Rewrite `state.dat` keeping only what stays linked (keys, partner key, token, cancel token, support ID, pairing flags), own name and picture, About-you completion, settings, and non-personal message IDs/timestamps needed against replay. Remove received, last sent and outgoing messages, partner name/picture/nickname/override and `PartnerProfileAt` (so the server's stored partner profile is accepted on reconnect). Delete every other file under `%LOCALAPPDATA%\LittleHearts` (logs, caches, temp files, other profiles). Clear notifications, remove registry and start-at-login entries as today. If there is nothing linked or the file cannot be rewritten, never leave messages behind: wipe.
4. Unchecked: today's behaviour (unlink, wipe all). If the unlink did not reach the server, still wipe, and tell the person (not in silent mode) that the partner may stay linked for up to 30 days. Pass that back from `--uninstall` by exit code.
5. Install, reinstall or another version over kept data reconnects by itself. If the server says unlinked (check `server/src` for what a `hello` with a deleted pair actually returns), wipe and start fresh. An unknown or bad setting falls back to its own default without resetting the other settings. Unreadable data starts fresh; a passing read error must never wipe.
6. README "Uninstall" section, both OSes, short and plain. Windows: the checkbox, what stays, the file. Mac: dragging to the Trash leaves everything behind; list `~/Library/Application Support/io.github.neelapatel.littlehearts/default/secrets.json` and `state.json`, and `~/Library/Preferences/io.github.neelapatel.littlehearts.plist`. Do not claim anything about the Mac in-app uninstaller beyond what the README says now (another task is changing the Mac app).

## Tests
Add to the existing test projects: the keep-state trim, the keep and wipe cleanup (temp folder and a test registry subkey, never the real ones), reconnect with kept data, server-says-unlinked, bad setting fallback, locked file not wiped. Run all Windows tests.

## Hard limits
- Little Hearts is installed and RUNNING on this computer with real data. Never run the app, the installer or an uninstaller, never touch `%LOCALAPPDATA%\LittleHearts`, `%LOCALAPPDATA%\Programs\LittleHearts`, its registry entries, or its processes.
- Never use the live relay, never deploy, do not commit or push.

## Report
Write `docs/briefs/keep-pairing-win-report.md`: short, what changed, test results, what is not checked.
