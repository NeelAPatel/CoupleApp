# Windows: tray menu label

Work only in this folder (`windows/LittleHearts` and, if needed, `windows/LittleHearts.Core*`). Do not commit, do not launch or control the GUI app, keep the change small. Prefer Microsoft's own way; custom code last.
Do not change how the panel opens or closes (PanelWindow); that is a later task.

## 1. Quit label shows the build
`TrayController.cs` has `Quit Little Hearts`.
- Built from a linked git worktree: `Quit Little Hearts (worktree: <worktree folder name>)`
- Built from the main checkout on branch `dev` (or another non-`main` branch): `Quit Little Hearts (<branch>)`, so `(dev)`
- Built from `main`, a detached HEAD, or without git: `Quit Little Hearts`

Detect this at build time (MSBuild target that runs git and embeds the result, for example as `AssemblyMetadataAttribute`). The build must still succeed without git. Rebuilding after a branch switch must pick up the new value. No paths or user names may end up in the binary, only the label. Apply the suffix to the tray tooltip too only if it is a one-line change.

## 2. Menu text is cut off
With `ContextMenuMode.SecondWindow` (H.NotifyIcon.WinUI 2.4.1) the menu currently renders `Quit Little` and drops `Hearts`. The longer labels above must show in full at 100%, 150% and 200% scaling. Find the cause (check the library's source or issues) and fix it the simplest supported way, keeping the Fluent look if possible. Note the comment in `CreateMenu`: replacing `ContextFlyout` crashes the app.

## Report
Write `docs/briefs/win-tray-fixes-report.md`, under 30 lines: cause of 2, files changed, build result and test result, what could not be checked without the GUI.
