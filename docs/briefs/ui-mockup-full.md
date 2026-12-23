# Brief: rebuild `mockup/ui-v2/` as a thorough, clickable prototype

The first pass is too thin: two flat look-alike boxes picked from a dropdown. Neel wants a proper prototype of the whole app. Rewrite freely. Touch only `mockup/ui-v2/`; do not commit. Read `docs/plan.md` (features and rules) and `ui-mockup.md` (still applies: screens, same layout on both platforms, pink accent, no real names or IDs, no build step). Write readable, unminified code split into small files.

## It behaves like the app
- The two desktops are the two partners: a shared in-page state. A message sent on the Mac arrives on Windows and the other way round. Pairing, confirming emoji, clearing, unlinking, avatar and settings all work end to end with no screen dropdown.
- A side "Demo" rail (outside the desktops) offers: theme (System/Light/Dark), jump-to-state list covering every state below, partner online/offline per side, server offline, receive a message, reset.
- Clicking the tray / menu bar icon opens and closes the panel; clicking the desktop closes it; right-click opens the menu anchored to the icon.

## Every view and state (both platforms unless stated)
First run; create code (Copy, New code, live countdown, expired → refreshes); waiting for partner; enter code (six boxes, paste, wrong-code error, connecting); compare emoji; waiting for the other's confirmation; mismatch; paired main; empty; long 150-character message; emoji-only message; composing with counter; Sending / Sent / held because partner offline; server offline; update needed; settings; avatar picker (emoji grid with categories and search, plus recents); unlink confirm; partner unlinked you.

## Outside the panel (required by the plan, missing today)
- Mac menu bar item: circle avatar plus message text, truncated at about 30 characters. Full quiet: shrinks to avatar, small heart for a new message.
- Windows tray icon with a heart badge for a new message.
- Native-looking notifications (macOS banner top right; Windows 11 toast bottom right), honouring Notifications, Hide message text ("New message"), Sound (show a muted mark) and Full quiet. Clicking one opens the panel.
- A small, simple animation on a new message.

## Look
- Realistic desktops: wallpaper, full menu bar / full taskbar with clock, inline SVG icons only, no missing glyphs. Panel anchored where the OS puts it: under the menu bar item; bottom-right above the tray on Windows.
- The two must be obviously different platforms while sharing layout.
  - Mac: macOS 26 Liquid Glass as SwiftUI renders it: strong translucency and saturation blur, specular edge highlights, large concentric radii, capsule buttons, grouped inset settings lists, SwiftUI switches, segmented control, pop-up buttons.
  - Windows: WinUI 3: acrylic flyout, 8px corners, 4px control corners, settings as SettingsCard-style rows with icons, accent-underline text box, WinUI MenuFlyout with icons, ContentDialog, InfoBar for offline/update states.
- Use `@fluentui/web-components` on the Windows side only:
  - `import { setTheme } from 'https://unpkg.com/@fluentui/web-components@3.1.3/dist/web-components-all.min.js'` registers fluent-button, fluent-switch, fluent-text-input, fluent-textarea, fluent-dropdown, fluent-listbox, fluent-option, fluent-dialog, fluent-dialog-body, fluent-menu, fluent-menu-list, fluent-menu-item.
  - `import { webLightTheme, webDarkTheme } from 'https://esm.sh/@fluentui/tokens@1.0.0-alpha.22'`.
  - `setTheme(theme, element)` scopes a theme. Both imports are checked working in a real browser; your sandbox cannot reach them. The page must still work if they fail to load.
- Polish: consistent 4px grid, aligned edges, equal button heights, nothing clipped at 1280×800, thin themed scrollbars, visible keyboard focus, hover and press states, short transitions.

## Report
Under 12 lines: files, what you checked, what you could not. Syntax-check all JS.
