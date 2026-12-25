# Keep pairing Mac: remaining work

Spec: keep-pairing-mac.md. git diff shows what exists. Edit only `macos/`. Do not commit. Keep it small. Do all five items; do not stop after one.

1. BUG, most important: after keep, `AppDelegate.uninstallLittleHearts` still calls `UninstallCleanup.remove` (twice) and `removePersistentDomain`, which erase the kept data. With keep checked: preserve `secrets.json` and `state.json` in the current profile folder and the preferences plist; delete everything else `UninstallCleanup` covers, including other profile folders and every other file in the current profile folder; still erase legacy keychain items. Add a `keep` option to `UninstallCleanup.remove` in CoupleCore so it is testable with temp roots, and test what stays and what goes. Check nothing rewrites or deletes files while quitting.
2. Corrupt data: `secrets.json`, `state.json` or the stored credentials that read fine but do not decode must start fresh (delete both files), in `Client.persistent()`/init. A read or permission error must throw and leave every file untouched. Test both.
3. Server says gone: a test that a client reloaded from kept data which receives `unlinked` wipes everything.
4. Fix the failing keep-cleanup test (credentials fixture decoding). Include that `messageID` and `messageReceivedAt` are kept (non-personal, against replay) unless that shows an empty message in the UI after reload.
5. Run `swift test --disable-sandbox` until it compiles and only sandbox-blocked tests fail. Rewrite keep-pairing-mac-report.md, short.
