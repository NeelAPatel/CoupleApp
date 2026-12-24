# Brief: no Settings until linked (Mac)

Work only in this folder. Change only `macos/` and this file's report section. No commit, push or deploy. Minimal change.

Until two people are linked (`model.state.isPaired`, i.e. confirmed by both; an offline but linked app counts as linked) there is no Settings:
- status item right-click menu: no "Settings…" item (no doubled separator);
- app menu "Settings…" and Cmd+, do nothing (hide or disable the item);
- `showSettingsWindow` itself refuses, so no other path can open it; check reopen, notifications and buttons;
- if the link ends (unlink from either side) while the Settings window is open, close it, including any sheet on it.
All of it returns once linked, without restarting.

Run `sh build-app.sh`-style tests: `swift test --disable-sandbox` with the cache paths in build-app.sh. Append at most five lines to this file saying what changed.

## Report
- Settings menu entry and shortcut are disabled until confirmed pairing; the status menu omits Settings without an extra separator.
- Settings opening is guarded, and unlinking closes the Settings window and any attached sheet.
- `swift test --disable-sandbox` passed: 33 tests, 1 relay integration test skipped.
