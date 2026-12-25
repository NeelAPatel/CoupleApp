# Brief: fix four 1.0.3 audit findings (Windows only)

Touch only `windows/`, plus the Windows lines of `README.md`. Keep it small. Python is not installed: edit with apply_patch.

1. **Keep-pairing uninstall fails to save or clean.** Owner's decision: retry a few times, then **stop the uninstall with nothing removed** (app, registry entries, Run key and saved data all stay) and show an error that gives the **full path of each file** that needs looking at, e.g. "Couldn't keep your pairing. Check these files, then try again, or uncheck the box:" followed by the paths. Today `UninstallCleanup.KeepAsync` catches the failure and erases everything, and `installer/LittleHearts.iss` runs it in `usUninstall`, too late to stop. Run the keep step before Inno removes anything (for example in `InitializeUninstall`, after the choice dialog, returning False on failure). Save the trimmed state before deleting anything else. The app must hand the failing path(s) to the installer. No message box in a silent uninstall without `/ASK`, but still stop.
2. **Unchecked uninstall cannot delete.** Retry, check the data folder is really gone after the installer's fallback `DelTree`, and if not, show the full path of each remaining file to delete by hand.
3. **Unchecked uninstall with only `keys.dat` left** never unlinks: `App.xaml.cs` checks `File.Exists(state.dat)` only. Attempt the unlink when either file exists.
5. **Leftover key copy after a downgrade.** At startup, when `state.dat` loads fine and is unpaired (no token or not confirmed, and no pairing or unlink in progress), delete `keys.dat` and `*.bad`. Never do this when a file is locked or unreadable.

Add tests for each in `LittleHearts.Core.Tests` (update the existing test that expects a failed keep to erase). Run `dotnet test windows/LittleHearts.Core.Tests`; registry tests may fail in your sandbox. Do not commit. Report in `docs/briefs/audit-fix-win-report.md`, under 20 lines.

## Review of the first pass: fix these

a. `KeepAsync` throws whenever `LoadAsync` returns null and the folder is not empty. A never-paired install has only `app.log`, so it could not be uninstalled with the box checked. Fail only when `state.dat` or `keys.dat` exists and cannot be read; otherwise erase the data folder as before.
b. Toast history is now cleared only for the unchecked choice. A keep uninstall must clear it too (notifications can show message text), after the keep step has succeeded.
c. The error must name the file(s) that actually failed, not every file in the folder. Have the app write the failing full path(s) to a report file (path passed by the installer, e.g. in `{tmp}`) and show those. Collect every locked file, not only the first. If the report is empty, fall back to the `state.dat` and `keys.dat` paths.
d. In `AtomicFileStorage.LoadAsync`, a locked leftover copy must not stop the app from starting: catch and log it, delete nothing.
e. The installer must compile: build with `windows/build-installer.ps1` if the sandbox allows, and say so if it does not.
