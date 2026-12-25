# 1.0.3 audit fixes, Mac

Edit only `macos/`. Keep it small. Do not commit. Never touch installed app data or the live relay; tests use temp folders and fake transports.

A. Unchecked uninstall (`Client.unlink`, `unlinkForUninstall`, `AppDelegate.uninstallLittleHearts`): if deleting the key copy or a `.bad` file fails (`removeBackupAndBadFiles` throws), the unlink must still be sent to the server. `unlinkForUninstall` returns true only if the server confirmed the unlink (or there was never a pairing). If it is not confirmed, or any local file could not be removed, show a warning that lists the paths left and never report success. A failed deletion must never make an unlinked pair restorable: do not rewrite the copy afterwards.
B. Startup (`Client.init`): if saved data reads and decodes fine and is unpaired (no credentials), delete `secrets.backup.json` and `secrets.backup.json.bad`. Never do this after a read error, or when the main file was bad or missing (restore rules stay as they are).

Add a focused test for each (A: make deletion fail with a temp folder or a directory in the way, assert the unlink frame is sent and the result is not success; B: stale copy removed, and kept in the restore cases). Run `swift test --disable-sandbox` with caches under macos/.cache.
