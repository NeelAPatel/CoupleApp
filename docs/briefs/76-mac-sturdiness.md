# 76.2 Mac sturdiness (1.0.5)

Read `AGENTS.md`, `docs/plan.md`, `docs/conventions.md` first. Work only in this worktree. Smallest change that works; use the Apple-documented API or tool before custom code. Do not commit or push.

## Rules
- No computer use: do not look at the screen or drive the mouse or keyboard (no screenshots, screencapture, System Events clicks). Check with tests, logs and the command line only, and list in the report what needs checking by eye or by hand.
- Never launch, install over, stop, or read the data of the public app "Little Hearts" (`~/Library/Application Support` data and Keychain items of the public identity included).
- Never deploy a relay or contact the live one. Test only against the local relay: `.github/scripts/with-local-relay.sh swift test --package-path macos --skip CrossPlatformTests --skip UpgradeTests` (delete `server/.wrangler` before each repeat).
- The repo is public: no keys or personal details.

## Fixes (Mac only, each with tests)
A. Damaged saved data must not lose the pairing, including uninstall with "Keep pairing". Find every way a corrupt, truncated or unreadable state/secret/backup file (`Storage.swift`, `LocalDataCleanup.swift`, `Client.swift`) ends in a lost pairing, and fix it. Never delete or overwrite the last good copy of the credentials because another file would not parse.
B. An old key backup must not restore an old pairing after a downgrade. Released 1.0.3 code (`git show v1.0.3:<path>`) can replace 1.0.4+: it may unlink or re-pair without knowing about newer files or markers, leaving a stale backup that the newer app would later restore. Make the newer app detect and refuse a stale backup. The server change for drop-while-pairing and Windows are not yours.
C. Drop while pairing: if one side drops while pairing, the other must reset too, not only when the app is reopened. The relay change belongs to another thread (do not edit `server/`). Do what the Mac client can do with the current protocol (read `server/src/relay.ts` and the message format doc in `shared/`), covering both a lost connection here and notice about the partner. State exactly what you need from the server (frame name, fields, when it is sent) and, if useful, handle that frame in the client already, ignoring it when absent. Do not change the message format otherwise.
D. Trim the app in `macos/build-app.sh`: drop the x86_64 half of the release build, strip debug symbols from the shipped binary before `codesign` (Apple's `strip`), and state the macOS 26 minimum in Info.plist (`LSMinimumSystemVersion`). Check `.github/workflows` and `.github/scripts` for anything that expects Intel.

## Checks
- The tests above pass, with no skips added. Run `.github/scripts/format.sh mac`.
- `sh macos/build-app.sh` (Developer build) succeeds.
- `.github/scripts/upgrade-test.sh mac` if it runs locally (see the workflow); say if it did not.

## Report
Write `docs/briefs/76-mac-sturdiness-report.md`, short: what changed per item, how each was reproduced, test results, what you could not check, the server request for C, and the manual steps only a person can do.
