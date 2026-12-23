# Mac Settings window: Neel's fixes (23 December 2026)

Change `macos/` only. Follow `docs/briefs/mac-settings-window.md` otherwise. Use system SwiftUI components and macOS 26 Liquid Glass styling (check `Package.swift` for the deployment target; guard with availability if needed). No hand-drawn imitations.

1. **Header:** centre it. The outline heart and arrows sit at the exact horizontal centre, with the two avatars spaced evenly on either side. Unpaired: your avatar alone, centred.
2. **Title bar:** the root page shows the old short AppKit title bar while pushed pages show the tall Liquid Glass toolbar with the round back button. Use the tall glass style on every page, with no jump when navigating (for example a persistent unified toolbar on the window, full-size content view).
3. **Focus ring:** a blue ring appears on the avatar button unprompted when a page opens. No control should show a ring until the user navigates by keyboard. Keep keyboard accessibility.
4. **Name:** it reads as plain text. Make it an obvious text field with a visible border or field background, on both profile pages.
5. **Widest width:** replace the Stepper with a pop-up menu `Picker` on the right of the row, like System Settings "Recent documents … 10 ⌃⌄". Label "Widest width", options 10, 12, 14 … 30, default 30. Clamp or round stored older values to an option. Keep truncation as it is.
6. **Top padding:** give each page proper space between the toolbar and the first card; content must not sit against or under the toolbar.
7. **Polish:** Liquid Glass where the system offers it (for example glass button styles for Cancel and Save), consistent spacing and alignment. Cancel and Save should not sit inside their own grey card.

## Check
From `macos/`: `swift build` and `swift test`. Do not launch the app, do not commit, do not touch `windows/`. Append up to 12 lines to `docs/briefs/mac-settings-window-report.md`. Edit the source files; do not stop after reading. If something blocks you, name it.
