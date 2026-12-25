# 75 · Safe install-over (Windows) report

## Changes

### A. Installed behavior and identity

- Added `LittleHeartsInstalledBuild` as a build switch. `windows/build-installer.ps1` enables it for every installer, so Developer and public installers both get single-instance activation and open the panel on a manual launch.
- Kept identity and relay selection behind the public opt-in. Mutex, quit-event and activation-event names still come from the selected identity, so the Developer and public apps do not signal or block each other.

### B. Public opt-in and release workflow

- Renamed the Windows environment opt-in to `LITTLEHEARTS_PUBLIC=1`. The release workflow passes it only for `main`; trial builds stay Developer builds.
- Updated the Mac release job to pass `LITTLEHEARTS_PUBLIC=1` only on `main`. Trial builds now expect `Little Hearts Developer.app` and `LittleHearts-Developer-X.Y.Z.dmg` through smoke test, upload and draft publish paths. The public DMG name is unchanged.
- The public Mac smoke test copies the app to `/Applications` before opening it. Checked `macos/Sources/CoupleApp/main.swift`: the install-location guard only runs for release builds, so Developer builds have no matching guard.

### C. Safe install-over

- Inno Setup compares the incoming version with the installed `DisplayVersion`, falling back to the installed executable's file version. An older installer aborts during `InitializeSetup`, before installation writes.
- Replaced forced close during setup with a quit-event request and a bounded wait for the same identity's mutex to disappear. Setup returns an error and leaves the files alone if the app does not exit. `v1.0.3` listens for `Local\LittleHearts-quit-default`, which is the event used by the new public installer.
- Public builds check their executable path against the identity-specific install location recorded by Setup before handling startup, pairing-check or uninstall commands. A copied public executable outside that directory exits before reading or writing public data; the default `%LOCALAPPDATA%\Programs\LittleHearts` directory is used if no location is registered.
- A keep-pairing uninstall retains the identity's Run entry. Its presence or absence follows the user's start-at-login choice and survives reinstall at the same path. A full unlink uninstall still removes it.

## Checks

- `dotnet test windows/LittleHearts.Core.Tests/LittleHearts.Core.Tests.csproj --no-restore --nologo`: **passed**, 120 passed, 20 skipped, 0 failed. The skipped cases require relay or cross-platform integration setup. An initial sandboxed run could not create the suite's temporary HKCU keys; the rerun with test permission passed.
- `dotnet test windows/LittleHearts.Core.Tests/LittleHearts.Core.Tests.csproj --no-restore --nologo -p:LittleHeartsInstalledBuild=true -p:LittleHeartsPublicIdentity=true --filter FullyQualifiedName~BuildIdentityTests`: **passed**, 5 passed.
- `dotnet test windows/LittleHearts.Avatar.Tests/LittleHearts.Avatar.Tests.csproj --nologo`: **passed**, 15 passed.
- `windows/build-installer.ps1` with `LITTLEHEARTS_PUBLIC=0` and `NuGetAudit=false`: **passed**. It built the Developer app and compiled `windows/dist/LittleHeartsDeveloper-Setup-1.0.4.exe`. No installer or app was run. The first publish attempt stopped because the unreachable NuGet vulnerability endpoint raised `NU1900` as an error; disabling the audit lookup for the retry allowed the cached packages to build.
- Public installed app compile with `dotnet build windows/LittleHearts/LittleHearts.csproj -c Release --no-restore --nologo -p:LittleHeartsInstalledBuild=true -p:LittleHeartsPublicIdentity=true`: **passed**, 0 warnings, 0 errors. The app was not run.
- `dotnet format whitespace windows --folder`: **passed**. The `.github/scripts/format.sh windows` wrapper could not start Git Bash in the sandbox (`CreateFileMapping ... Win32 error 5`); the wrapper's underlying formatter command passed directly.
- `git diff --check`: **passed**.

## Untested

- No installer or app was run on this PC, and no live relay was contacted.
- Downgrade refusal, quit timeout, `v1.0.3` quit compatibility, public-copy data protection and login-choice persistence were verified by code/tests or compilation only, not by an installer run.
- The release workflow and Mac smoke test were not run on a Mac runner.
- The 20 skipped Windows core tests need relay or Mac integration setup.

## Manual test steps

Run these only in disposable Windows VMs with the live relay blocked.

1. Install and launch the public `v1.0.3` build, then run the public `1.0.4` installer. Confirm the old app exits politely and the install completes. Repeat with a test app that holds the public mutex without handling the quit event; confirm setup reports that it could not close the app and leaves the installed files unchanged.
2. Install public `1.0.4`, then run the public `v1.0.3` installer in normal and silent modes. Confirm both refuse before changing the installed files, and the silent run exits nonzero.
3. Copy the public executable to Downloads and launch it, including with `--check-pairing` and `--uninstall`. Confirm it shows the install-location alert and does not touch the installed public data. Also confirm a legitimate custom install directory launches successfully.
4. Set start-at-login on, upgrade, and verify the Run entry remains. Repeat with it off and verify the entry stays absent. Then use keep-pairing uninstall and reinstall for both choices; confirm pairing and the choice remain.
5. Install both identities and launch each. Confirm Developer and public can stay open together and that launching either identity does not activate or quit the other.

On a Mac runner, verify the `main` build opens from `/Applications`, and a trial artifact uses the Developer app and DMG names through upload and draft publish.
