# Fix: Windows uninstall can leave data behind (1.0.2)

Be quick. Smallest change.

## Evidence (build bbd45fd, silent uninstall)
- The app was running and paired (`default\state.dat` 1398 bytes). `unins000.exe /VERYSILENT` exited 0.
- Five seconds later `default\state.dat`, `default\app.log` and `pair-expiry\app.log` were still there. `pair-expiry` had been modified during the uninstall, so a delete had started.
- The same build with an unpaired app, running, removes everything (traced: unlink, then delete, folder gone).
- The pairing may have been made against a different relay than the one this build uses.

## Do
1. Read `App.UninstallAsync` (windows/LittleHearts/App.xaml.cs), `UninstallCleanup`, `UninstallUnlink`, `CoupleClient` start/unlink/quit/dispose, `ClientLogging`, and `windows/installer/LittleHearts.iss`. Find how the paired, running case can leave these files (for example the running app still alive and writing when the delete runs, or a delete error that is swallowed).
2. Make cleanup reliable whatever the cause:
   - `--uninstall` waits for every other LittleHearts.exe process from the same install folder to exit, and kills it if it does not, before unlinking and deleting.
   - Deleting retries, carries on past one locked file, and verifies the folder is gone.
   - The installer also deletes `{localappdata}\LittleHearts` itself after the app's files are removed (backstop), so a failure inside the app cannot leave data.
3. Add tests in windows/LittleHearts.Core.Tests for what can be tested (locked file, retry, verification). Put testable logic in LittleHearts.Core.
4. The `Trace(...)` lines in App.xaml.cs are temporary and mine; keep them working.

Do not commit, install, or uninstall anything. You may run `dotnet build` and the tests that need no network.
End with a short report: cause (say if only inferred), change, tests.
