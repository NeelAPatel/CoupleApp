# Brief: try one documented close-after-pick path (branch about-you, `macos/` only)

No commit, push, branch change or app launch. Documented public API only.

Run 1 showed the floating emoji panel disappear when the popover closed and the app ran `NSApp.hide`. Hypothesis (unproven): hiding the app dismisses the panel. Try it without losing the popover, only after an **accepted** pick:

- Keep the popover up: `NSWindow.canHide = false` on the popover window (and dismiss covers if needed), `popover.behavior = .applicationDefined` for the moment.
- `NSApp.hide(nil)`, then on the next turn(s) `NSApp.unhideWithoutDeactivation()` / activate, make the popover window key, restore `canHide` and `.transient`.
- Existing `popoverDidClose`, resign-active and cover handling must not close or re-hide anything because of this round trip. A later outside click and Escape must work as before.
- A pick must not trigger it when no panel was opened by the avatar button (ordinary text input elsewhere is unaffected). It applies to every avatar picker; in the Settings window the window must also stay visible.
- Keep the wiring small (a callback or notification to AppDelegate is fine). Log each step (opt-in only), plus the existing after-pick snapshots, so one run shows: panel gone or not, popover visible and key, anything closed.

`swift test` and the test build must pass as before. Report in `docs/briefs/mac-emoji-close-try-report.md`, short.
