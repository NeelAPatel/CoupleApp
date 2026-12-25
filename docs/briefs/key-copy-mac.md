# Saved key copy: Mac (Neel approved 2026-12-25)

A damaged or missing main file must no longer break the pairing. Edit only `macos/`. Do not edit docs/plan.md, README.md, windows/, server/, shared/, VERSION. Keep the code small; no embellishments. Do not commit. Never touch the installed app's data or the live relay; tests use temp folders.

Read `macos/Sources/CoupleCore/{Client,Storage,LocalDataCleanup}.swift` and the uninstall sheet in `CoupleApp/SettingsView.swift`.

Rules:
1. Copy: `secrets.backup.json` next to `secrets.json`, holding only what is needed to stay linked (credentials, token, pair-confirming, cancel token as needed; no messages or names). Mode 0600, excluded from backups.
2. Written when pairing completes or keys change, and on first launch of an existing pairing.
3. `secrets.json` unreadable (decode failure) or missing while the copy is good: restore it and stay linked. Lost data starts fresh; partner profile comes from the server.
4. Only `state.json` bad: keep secrets, reset state only (still linked).
5. Never delete on decode failure: rename bad files to `<name>.bad`. This replaces the current delete-on-DecodingError block in `Client.init`. Unknown status or settings values fall back to defaults, not to "bad".
6. Read errors (locked, permissions) never restore or discard: throw, keep every file byte-identical.
7. Both key files bad: set aside, start unpaired.
8. Unlink, reset, server says unlinked, and the pairing-unfinished/cancel paths that drop keys: delete the copy and `*.bad` files first, then the rest, so an old copy can never bring back a dead pair.
9. Uninstall unchecked: erase copy and `*.bad`. Uninstall checked (keep): keep the copy, delete `*.bad`, and add the copy to "Files left" in the dialog. `UninstallCleanup` keep mode must preserve the copy. Trace cleanup must not remove the copy while paired, and must not treat it as a temp file.

Tests in `macos/Tests/CoupleCoreTests` for each rule, including: garbage secrets.json restores and stays paired; missing secrets.json restores; garbage state.json stays paired; both bad starts unpaired with *.bad present; chmod 000 leaves all files unchanged; unlink then relaunch with no copy; keep and wipe uninstall file lists. Update existing tests that expect deletion.

Run `swift test --disable-sandbox` (caches under macos/.cache) until only sandbox-blocked tests fail. Finish every rule before stopping. Write docs/briefs/key-copy-mac-report.md, short.
