# Brief: focus the message box when the panel opens (Mac)

Work only in this worktree. Do not commit, switch branches, or touch `windows/` or `shared/`. Keep the change small; SwiftUI/AppKit's own ways (`FocusState`, app activation), no hacks. Only read what you need: `macos/Sources/CoupleApp/AppDelegate.swift` (`showPopover`, the Escape monitor), `PairedView.swift` (`replyField`), `PanelRootView.swift`.

## Behaviour
- Opening the panel from the menu bar item (also the menu's "Open", a notification click, Dock reopen) on the paired screen leaves the message box focused with a caret, in a key window, so typing works with no extra click.
- Works on every open, not only the first (the hosting controller and SwiftUI view live on between opens), and when the paired screen appears again after another screen.
- A draft left in the box keeps its text with the caret at the end, not all selected (macOS selects all when a field takes focus, so typing would replace the draft).
- Other screens keep today's behaviour exactly (nothing focused, except the code boxes on enter-code).
- Today `showPopover()` clears first responder asynchronously ("Nothing starts focused"); that must not undo the new focus.
- Do not change: outside-click closing, the popover height animation, menu bar animations, right-click menu, Escape handling.

## Verify
`cd macos && swift build -c release` and `swift test`, with a cache path inside the folder as `build-app.sh` does, plus `--disable-sandbox`. Do not launch the app, use the live relay, or touch the keychain or saved data.

## Report
Write `docs/briefs/focus-compose-mac-report.md`, short: files changed, build and test results with counts, anything unsure. No personal paths or names.
