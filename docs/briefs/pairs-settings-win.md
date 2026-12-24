# Windows: no Settings until linked

Worktree `F:\LocalProj\CoupleApp\.worktrees\pairs-screens`, branch `pairs-screens`. Windows only. Rule (docs/ui-spec.md): no Settings until two people are linked. No button, tray item or shortcut reaches it, and an open Settings window closes when the link ends.

"Linked" means `client.State == ClientState.Paired`. `UnlinkPending` and all pairing states are not linked.

## Changes
1. `windows/LittleHearts/TrayController.cs`: the tray menu's Settings item is visible only while linked, updated live through the existing `UpdateMenu`. Rename the field `unlinkItem` to `settingsItem`. Keep the menu built once (see the comment on `CreateMenu`).
2. `windows/LittleHearts/App.xaml.cs`: `ShowSettingsWindow` does nothing unless linked. An open Settings window closes when the state leaves Paired (subscribe to `client.Changed`, marshal to the UI thread, unsubscribe on shutdown). If `confirmUnlink` or a dialog is open when that happens, it must not throw.
3. Check there is no other way into Settings while unlinked (panel pages, shortcuts, notification activation). Report what you checked.

Smallest change that does it. No new abstractions.

## Verify
- `dotnet test windows/LittleHearts.Core.Tests`
- Neel's copy of the app is running from `windows/LittleHearts/bin` and locks it. Do not stop it or any other process you did not start. Build the app to another output folder, e.g. `dotnet build windows/LittleHearts -p:Platform=x64 -p:OutDir=<a folder under %TEMP%>\`, and do not leave build output in the repo.
- If you launch the app, set `LITTLEHEARTS_PROFILE` to a fresh test name, and stop only that process.

Do not commit, push, merge or deploy. Write a short report to `docs/briefs/pairs-settings-win-report.md`.
