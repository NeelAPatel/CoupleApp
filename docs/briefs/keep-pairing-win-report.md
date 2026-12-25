# Keep pairing on Windows: report

- Uninstall now asks one question with **Keep pairing for reinstall** checked. A silent uninstall keeps and shows nothing.
- Keep: `state.dat` is trimmed (no messages, no partner name or picture) and every other file is deleted. If that fails, everything is erased and the person is told.
- Wipe: as before, plus a notice when the server could not be reached.
- A bad setting now falls back to its own default only. An "unlinked" answer after a reinstall starts fresh.
- README Uninstall section covers both systems.

Tests: Core 106 passed, 2 skipped (test relay), Avatar 15 passed. Installer builds against the test relay.
The dialog and uninstall paths were driven with a copy of the installer that had its own AppId, folders and a stand-in app: silent, cancel, keep, wipe with server unreachable, failed keep, and running `unins000.exe` directly.

Not checked: the real installer installing over or removing a real copy, real reinstall or downgrade on one PC, uninstalling from Windows Settings, other display scaling, dark mode.
`VERSION` is still 1.0.2.
