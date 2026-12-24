# Brief: Mac avatar panel, fix what run 1 proves (branch about-you)

Mac side only (`macos/`). Do not commit, push, switch branch or launch any app. Documented public API only: no private API, no posted events, no custom picker (keep the system emoji panel). Keep the change small. Logging stays opt-in; never log picked characters or text.

Read `docs/briefs/about-you-mac-emoji.md` (earlier attempts and results: do not repeat ones shown to fail) and `docs/briefs/mac-emoji-run1-log.md`.

## Observed on screen in run 1 (pair two copies, confirm, About you, one click)
- One click opened the floating "Emoji & Symbols" panel (another process, layer 20; popover layer 25; dismiss covers layer 3). Within 250 ms it was on screen. So the intermittent first-click failure did not reproduce this run.
- Panel at x=740 y=338 (top-left coords), avatar at about x=1504 y=152. `firstRect` returned a zero rect, so the panel used its own remembered place.
- One mouse pick reached the avatar. The receiver resigned first responder, but the panel was still open 2.5 s later.
- One click outside the popover: popover closed, the app ran NSApp.hide, and the panel disappeared with it. That is the only thing seen to close the panel.

## Want
1. Close the panel after a pick while the About you popover stays open. Check the SDK headers for a documented way (for example NSTextInputContext activate/deactivate, window or app level calls). No flashing of the popover. If nothing documented can work, say so and change nothing for this.
2. First click: only harden it if the code or log supports a real cause; say how sure you are.
3. Position: only if there is a documented way that was not already shown to drop mouse picks.
4. Add the log lines needed so one more run shows whether each change worked, including window snapshots at 100, 500 and 1500 ms after an accepted pick.

Check `cd macos && swift test` (use the repo-local cache flags as before) and `LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh`. Report briefly in `docs/briefs/mac-emoji-run1-fix-report.md`: cause, change, confidence, and exactly what run 2 should check.
