# Brief: 1.0.4, Mac half

Read `AGENTS.md`, `docs/conventions.md` and findings 1-3 and 6 of the update audit summary below. Swift/SwiftUI, AppKit only where needed. Small diff, no new dependencies, no embellishments.

## Safety
- Never launch, install, stop or read the data of the public "Little Hearts" app: `/Applications/Little Hearts.app`, `~/Library/Application Support/io.github.neelapatel.littlehearts`, its defaults, keychain items and login item.
- Never launch a public-identity build. Compiling one is fine.
- Do not edit `.github/workflows/*`, `VERSION`, `windows/`, `server/`. Do not commit, push or switch branches.

## A. Every build is "Little Hearts Developer" unless explicitly public
- Public identity needs `LITTLEHEARTS_PUBLIC=1` for `macos/build-app.sh` and `macos/build-dmg.sh` (compile flag of the same name). It replaces `LITTLEHEARTS_RELEASE`, which must no longer give a public build. Only CI's release from `main` will set it.
- Public build: every identifier stays exactly as today (bundle ID, data folder, live relay, app name, executable name, `dist/Little Hearts.app`, `dist/LittleHearts-X.Y.Z.dmg`), so public 1.0.3 upgrades in place and keeps its pairing.
- Developer build (the default): bundle ID `io.github.neelapatel.littlehearts.dev`, data folder `io.github.neelapatel.littlehearts-test` (both as today, so existing test pairings survive), name "Little Hearts Developer" everywhere the user sees a name (bundle, menus, alerts, tooltips, headings, uninstall, notifications, DMG volume and contents), executable `LittleHeartsDeveloper`, `Little Hearts Developer.app`, `LittleHearts-Developer-X.Y.Z.dmg`, test relay, its own login item. The update check must never offer to replace a Developer build with the public app.
- Trial mode (`LITTLEHEARTS_TRIAL`) is removed; it is just Developer. `LITTLEHEARTS_DMG_TEST` is now the plain Developer DMG. `LITTLEHEARTS_TEST_BUILD=1` stays as a debug Developer build in `dist-test/`. `LITTLEHEARTS_PUBLIC` with `TEST_BUILD` is an error.
- Update `run-test.sh`, the upgrade test script and tests if they depend on any of this.

## B. Safe install-over
Put the decision logic in `LittleHeartsCore` as small pure functions with unit tests.
1. Only the installed copy owns public data. A public build running from anywhere other than `/Applications` or `~/Applications` shows a short alert asking to move it to Applications, and quits before creating, reading or writing any data.
2. No second writer. A public build never takes a `default-2` slot: if slot 1 is locked (an older 1.0.3 holds the same lock), alert that Little Hearts is already running and quit without touching data. Developer keeps its multiple slots.
3. Older never overwrites newer. Keep a small marker in the data folder with the highest app version that has used it. If the running version is lower, alert to install the newer version and quit before writing anything. A missing or unreadable marker means proceed. Uninstall with "keep pairing" must keep the marker; a full erase removes it.
4. Start at login survives a replacement. Persist the user's choice. When the installed copy first runs after a version change and the choice was on but the login item is `notRegistered` or `notFound`, register again. Never override `requiresApproval` or an off choice. Coming from 1.0.3 with no stored choice: if the item is enabled, store on; otherwise change nothing. Developer only registers a login item when it is in an Applications folder.

## Done when
- `swift build --package-path macos`, `swift test --package-path macos --skip CrossPlatformTests --skip UpgradeTests --skip IntegrationTests` pass.
- `sh macos/build-app.sh` produces the Developer app; check its Info.plist.
- `.github/scripts/format.sh mac` run.
- Write `docs/briefs/developer-identity-mac-report.md`, under 40 lines: what changed, test results, what is untested, and anything the workflows must change (env var, artifact names, smoke test).

## Audit findings (summary)
1. Trial CI and the default DMG build public packages.
2. Startup deletes both data files on a decode error (report whether still true on Mac; do not change it).
3. Extra Mac copies can take another profile; keep-uninstall removes sibling profiles (public must not be affected after B2).
6. A moved or replaced app can leave a broken or wrong login item.
