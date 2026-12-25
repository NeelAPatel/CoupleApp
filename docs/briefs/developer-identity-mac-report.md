# Developer identity Mac report

Status: implemented; Developer build and checks completed.

- Startup creates the support folder before writing the version marker; marker write failure no longer quits.
- Start at login stores the user's choice and last-run version. An enabled 1.0.3 item is adopted; missing items are restored after a version change only when the choice is on and the app is installed.
- Developer supports login items, but registration is limited to `/Applications` and `~/Applications`.
- User-facing app names in CoupleApp use `AppStorageIdentity.displayName`; accessibility identifiers and autosave names remain stable.
- The upgrade script and Swift test contain no `LITTLEHEARTS_RELEASE`, trial-mode, or stale user-facing app-name references. The Windows script section is unchanged.
- `format.sh mac`: passed.
- Outside the sandbox: 98 Mac tests, the Mac and Windows cross tests and the upgrade test from each release all pass.
- Claude's review fix: a fresh install still starts at login by default (the first pass had dropped that).
- The built Developer app launched and stayed running for 8 seconds.
- `sh build-app.sh`: passed. The built plist has display name `Little Hearts Developer`, executable `LittleHeartsDeveloper`, and bundle ID `io.github.neelapatel.littlehearts.dev`.
- Mac startup moves malformed state and secret files aside as `.bad`; it can restore a valid secret backup. It does not delete both files on decode errors.
- Start-at-login registration was not exercised with macOS ServiceManagement; public build, drag install-over, the two blocking alerts and the Developer DMG were not tried by hand.

Workflow follow-up (workflow files were not changed):

- `.github/workflows/release.yml` still sets `LITTLEHEARTS_RELEASE`; change it to `LITTLEHEARTS_PUBLIC=1`. Its public DMG, app, executable and upload names stay unchanged.
- `.github/workflows/test.yml` builds the default Developer app but does not assert its identity. Check for `Little Hearts Developer`, `LittleHeartsDeveloper`, and `io.github.neelapatel.littlehearts.dev` in the built plist.
- Any Developer DMG artifact should use `LittleHearts-Developer-X.Y.Z.dmg`; public release artifacts remain `LittleHearts-X.Y.Z.dmg`.
- Keep the release smoke test on the explicitly public build and verify its public plist identity before opening it.
