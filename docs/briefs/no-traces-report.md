# No traces after unlink or uninstall (Windows), 24 December 2026

Status: built and tested, not merged. No installer or uninstaller was run, and the app was not launched.

## Before and after
| Case | Before | After |
|---|---|---|
| Unlink | Keys and messages cleared from state.dat. Logs (message IDs), temp state files, avatar images could stay | Those are erased too, on both sides. Offline: only the token and pending flag stay until the relay is told |
| Uninstall | App files, shortcut and Run value removed. State (with keys), logs, notification registrations stayed; partner stayed linked up to 30 days | `--uninstall` unlinks (5 s limit), then removes %LOCALAPPDATA%\LittleHearts, notification registrations and history, Run value |
| Uninstall while offline | Same as above | Everything local is removed. The relay link and any held message stay until the 30-day sweep; the partner still sees "linked" |
| Restart, sleep, logout, network loss, update | Kept, except a restart before About you finished unlinked | Kept, including before About you finishes. A locked state.dat no longer gets overwritten |

## What still stays
- A new app.log after unlink can hold generic lines (connected, state Unpaired). No partner data.
- window-size.json and own settings after unlink (removed by uninstall).
- Windows-owned: Prefetch, tray icon settings, installer/Defender/crash records, temp files made by the installer.
- Relay: tables hold nothing for the pair after unlink. Cloudflare keeps logs 7 days (support and message IDs, no text) and Durable Object point-in-time recovery up to 30 days. Expired unfinished pairing rows stay until the next request.

## Notes
- Uninstall also removes other local profiles (developer test folders) and ends every running LittleHearts.exe.
- A state saved mid-setup by the old build still unlinks on next start.
- The Mac app needs the same unlink erasing, safe state reads and the About you change. Not done or checked.

## Tests
Core 92, Avatar 15, 0 skipped (local relay); release x64 build and installer compile succeeded. CrossPlatformTests need a Mac.
