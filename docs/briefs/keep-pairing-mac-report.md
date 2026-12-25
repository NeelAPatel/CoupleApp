# Keep pairing Mac report

Done: uninstall sheet with "Keep pairing for reinstall" (checked by default), Cancel and Move to Trash; keep cleanup; wipe with an offline warning; unknown settings fall back to defaults; corrupt data starts fresh; a read error shows an alert and quits without touching files.

Checked:
- `swift test` against a local relay: 89 tests, 0 failures, 2 cross-platform tests skipped.
- Isolated trial app: both dialog states, a real keep uninstall (only `secrets.json`, `state.json` and the preferences file left, partner name and nickname gone), a real wipe uninstall (nothing left), corrupt `state.json` starts fresh, the offline warning appears.

Hand testing on the test relay (two scripted copies, real app code and real uninstall):
- keep uninstall, partner sends while gone, reinstall: reconnects, message and partner name arrive, nickname gone, settings kept
- partner unlinks while uninstalled: reinstall starts fresh
- wipe uninstall while online: partner is unlinked, nothing left
- unreadable state file: app stays on an alert, files unchanged
- upgrade from 1.0.2 and 1.0.2 over kept data: stays paired

Not checked: the 30-day expiry, two physical devices, the DMG install flow.

Isolation: dev and test builds now use bundle id `...littlehearts.dev`, and cannot delete the installed app's data. Builds made before this change still can, so do not uninstall from them.

After a keep reinstall, "Start at login" comes back on if it was on, and stays off if it was off.

README and VERSION are not changed on this branch.
