# Brief: Mac v1.0.0 release (key file, release switch, version, update button, DMG)

Work only in `macos/`, plus a root `VERSION` file containing `1.0.0`. Do not commit, push or deploy.
Keep the minimum target at macOS 26. Follow the existing code style; system SwiftUI controls only. No extras.

1. **Secrets in a private file.** Replace `KeychainSecretStore` with `FileSecretStore` (a `SecretStore`): one
   `secrets.json` in the profile folder (next to `state.json`), folder 0700, file 0600, excluded from backup
   (set the resource value again after every atomic write). No window where the file is world-readable matters
   because the folder is 0700. A missing file means empty; an unreadable or corrupt file must throw, never
   silently reset. Thread-safe. No Keychain migration; delete the Keychain code. Update tests
   (round trip, permissions, backup exclusion, separate profiles, remove).
2. **Release switch.** `LITTLEHEARTS_RELEASE=1 sh build-app.sh` sets a compile flag (`-Xswiftc -DLITTLEHEARTS_RELEASE`,
   separate build path from dev builds).
   - Release: relay `wss://littlehearts-relay.neobuilds.workers.dev/ws`.
   - All other builds: `wss://littlehearts-relay-test.neobuilds.workers.dev/ws`.
   - `COUPLE_RELAY` still overrides both.
   - The support folder is `io.github.neelapatel.littlehearts` in release and `io.github.neelapatel.littlehearts-test`
     otherwise, from one shared constant used by every place that builds that path (state, secrets, event log,
     slot locks, debug trace, ...), so a test build can never touch a real pairing.
   - Start at login: release builds register it once on first launch (remember that in UserDefaults, so a user
     who turns it off stays off; if registering fails, try again next launch). Non-release builds never call
     register; disable the toggle there.
3. **Version.** `build-app.sh` reads `../VERSION` (trimmed, fail if not X.Y.Z) into `CFBundleShortVersionString`.
   Settings > About already shows it; keep that.
4. **Update button** in Settings > About: "Check for updates". It GETs
   `https://api.github.com/repos/NeelAPatel/LittleHearts/releases/latest` and compares `tag_name` (vX.Y.Z)
   numerically with the app version. Up to date (same or older): say so. Newer, or the check fails for any
   reason (offline, 404, bad JSON): show a short line and a button that opens
   `https://github.com/NeelAPatel/LittleHearts/releases/latest` in the browser. No download in the app.
   Put the comparison in `CoupleCore` with tests.
5. **Release app and DMG.**
   - In release: universal binary (`--arch arm64 --arch x86_64`; find the product with `--show-bin-path`),
     no worktree/branch label suffix, and sign ad-hoc unless `LITTLEHEARTS_SIGN_IDENTITY` is set (never pick up
     the local Apple Development certificate automatically: it would publish a personal email).
   - Release output is `dist/Little Hearts.app`; `LITTLEHEARTS_TEST_BUILD=1` together with release is an error.
   - New `macos/build-dmg.sh`: runs the release build, stages the app with an `/Applications` shortcut, and uses
     `hdiutil` to write `dist/LittleHearts-<version>.dmg` (volume name "Little Hearts", UDZO, overwrite).
     It must work on a clean CI runner.

Check: `swift test` in `macos/`, a dev build and `sh build-dmg.sh` all succeed. Report briefly: files changed,
results, anything you could not do.
