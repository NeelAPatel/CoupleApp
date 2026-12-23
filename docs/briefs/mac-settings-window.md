# Mac: give Settings its own window

Change `macos/` only. No change to what is sent (`shared/protocol.md`). Read the code in `macos/Sources/` first. Native SwiftUI controls and system behaviour first (grouped `Form`, `NavigationStack`, `Toggle`, `Picker`, `Stepper`), AppKit only where needed, per Apple's HIG. Do not copy the Windows cards. Smallest change that does this; remove code it replaces.

## Window
Settings moves out of the popover into its own window. Every "open Settings" entry point (popover button, right-click menu, Cmd-comma if present) opens it and brings it to the front, including when "Show in Dock" is off. Opening it again reuses the same window.

## Layout, top to bottom
- **Header:** both avatars (you on the left, partner on the right) with an outline heart and arrows between; click one to edit it. When unpaired, only you.
- **Messages:** Auto-clear.
- **Appearance:** Theme.
- **Menu bar:** a choice "Show": "Avatar only" or "Avatar and message" (replaces the "Menu bar with no message" setting; keep a sensible value for existing users). With no message, show just the avatar, never the partner's name. "Widest width": a `Stepper` (up/down arrows, no slider), counted in characters, 10 to 60, default 30. It caps the menu bar text; short messages take less room.
- **Startup:** Start at login, Show in Dock.
- **Partner:** Unlink, keeping its confirmation. Only when paired.
- **About:** Version, Pairing ID with a copy button, Send log.
- No Quit in Settings; it stays in the right-click menu. No animation settings.

## Sub pages
In the same window, with a back button: "Your profile" and "Edit partner". Match the behaviour in `docs/briefs/win-profile-page.md` using Mac controls: one clickable avatar that opens the system emoji picker (no visible emoji text box), a name field, and on the partner page two separate switches "Their name" and "Their emoji" (current received value underneath, "Not sent yet" and disabled if none), then Cancel and Save. Cancel and Back discard. Client updates must not overwrite an unsaved edit. First-run profile setup keeps working.

## Check
From `macos/`: `swift build` and `swift test`. Add tests only for new logic in `CoupleCore`. Do not launch the app, do not commit, do not touch `windows/`.

Finish by writing `docs/briefs/mac-settings-window-report.md` (under 30 lines): files changed, build and test results, anything not done, and what to check by hand. Reply in under 12 lines. Edit the source files; do not stop after reading. If something blocks you, name it.
