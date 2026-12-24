# Settings reorganisation, Mac half

Layout approved by Neel (see `settings-reorg.md`). Settings only: nothing added or removed. Standard SwiftUI/AppKit per Apple's HIG. Change `macos/` only, smallest change, remove code it replaces.

## Window
Replace the single scrolling page with toolbar-style settings tabs: `NSTabViewController` with `tabStyle = .toolbar`, window `toolbarStyle = .preference`, one `NSHostingController` per tab, each tab with a title and SF Symbol. Window title follows the selected tab. Not resizable. Fixed content width (about 500); window height follows each tab's content (`preferredContentSize`), no clipped or needlessly scrolling tab, no large empty space. Remove the old `fullSizeContentView`, transparent title bar, empty toolbar item and `NavigationStack`. Every existing "open Settings" entry point, Cmd-comma, window reuse and close-when-unpaired keep working.

## Tabs, in this order
1. **Us** (person.2): the two avatars with the people's names under them (the real names the app already knows, with its existing default/fallback names; not "You"/"Partner"), click to edit as today; Pairing ID with Copy; Unlink partner… with its confirmation.
2. **Messages** (message): Auto-clear. Then: Notifications toggle (the word appears once, so no "Notifications" section header), permission message, Hide message, Hide partner name, Test notification, Open Mac settings (row label "Lock screen").
3. **Appearance** (paintbrush): Theme; menu bar options Show, Widest width, Avatar circle, Circle color.
4. **Animations** (sparkles): the existing `AnimationsSettingsView` (first message of the day, style tiles).
5. **General** (gearshape): Start at login, Show in Dock.
6. **About** (info.circle): Version, Send log.
`model.actionError` must still be visible on the tab where the action happens.

## Profile editors
They stay inside the Us tab: swap the tab's content for the editor (no navigation bar; a short heading "Your profile" / "Edit partner"), Cancel and Save close it. Leaving the tab or closing the window discards the edit as Back did before. Cancel/Save sit directly under the form, no large gap. Another branch is changing partner profile sync: do not change the editors' fields, bindings or model calls, only layout and the hint wording.

## Fixes
- Disabled rows must look dimmed (Hide message, Hide partner name, Test notification, "Their name" when nothing was sent).
- "Click to change emoji": when the app icon is shown (no emoji), say "Click to change" instead. Wording only.

## Check
From `macos/`: `swift build` and `swift test`. Do not launch the app, do not commit, do not touch `windows/`. Finish with `docs/briefs/settings-reorg-mac-report.md` (under 20 lines): files changed, build and test results, anything that differs. Reply in under 10 lines. Edit the source files; do not stop after reading.
