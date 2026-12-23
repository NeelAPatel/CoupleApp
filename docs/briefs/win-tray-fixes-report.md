# Windows tray fixes report

## Cause
- In `SecondWindow` mode, the flyout can size itself from the first menu item before it accounts for longer labels. [H.NotifyIcon issue #196](https://github.com/HavenDV/H.NotifyIcon/issues/196) documents setting `Width` on the first item as the workaround.
- The first item now gets a width measured from the quit label, with room for the menu chrome. Width is in device independent pixels and should scale with DPI.

## Build label
- MSBuild reads Git worktree, common Git directory, and branch at build time. A linked worktree adds its folder name; a regular checkout adds a non-`main` branch name. `main`, detached HEAD, and no Git add no suffix.
- The generated assembly metadata contains only the suffix label. A linked-worktree build produced `(worktree: win-tray)`; a build with Git removed from `PATH` succeeded with no suffix metadata.

## Files changed
- `windows/LittleHearts/LittleHearts.csproj`
- `windows/LittleHearts/TrayController.cs`
- `docs/briefs/win-tray-fixes-report.md`

## Verification
- Windows app build: passed, 0 warnings and 0 errors, both with Git and with Git unavailable. Build output was redirected to a temporary directory because sandbox writes to project `bin`/`obj` were denied.
- Core tests: 41 passed, 4 skipped, 0 failed.
- GUI appearance at 100%, 150%, and 200% scaling was not checked because this task prohibits launching the app.
