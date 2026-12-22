# Native notifications, rendered faithfully (changes to `mockup/` only; no dependencies; do not start a server or run git)

Core product only: no themes, accessories or custom popups. Follow Apple HIG for macOS and Microsoft Fluent / WinUI 3 guidance for Windows.

## New page `mockup/notifications.html`
A large, clear gallery, linked from index.html ("See notifications up close") with a link back. Static rendering plus a "Replay" button that runs each OS-like entrance animation. A light/dark switch. Respect prefers-reduced-motion. Put banner styles in `css/native.css` and build markup in `js/native.js`, both reused by the main mockup.

Show each on a matching desktop backdrop, rendered at about 1.5x real size for readability, with a one-line caption under each.

1. macOS banner: top right under the menu bar. About 344px real width, radius about 16px, translucent blurred material, SF system font stack 13px. Large rounded-square app icon (38px, inline SVG heart) leading; title semibold "New Message"; body up to 4 lines; "now" top right; partner avatar as a small rounded thumbnail trailing. Close button is a small circular × at the top-left corner, shown on hover/focus. No other buttons.
2. Windows 11 app notification: bottom right above taskbar, 364px real width, radius 8px, Mica/acrylic-like surface, 1px subtle stroke, Segoe UI Variable stack. Attribution row: 16px app icon, "Little Heart", "…" and × at right. Below: 48px circular avatar (appLogoOverride, circle crop) left; title semibold "New Message" (max 2 lines); body (max 4 lines), 14px. No action buttons.
3. Windows 10 toast: 364px, square corners, dark solid surface in both themes by default (light in light switch), 48px avatar left, title, body, "Little Heart" attribution in small muted text underneath, × top right. No "…".

Sample text: "Miss you so much 🥰 come home soon". Include a second long-message sample toggle to show truncation.

## Main mockup
- Remove the `Custom` style, the bubble and its hover code. Settings becomes "Show notifications": On / Off. Default On on both sides.
- When On, use the shared macOS banner on his Mac and the Windows 11 notification on her PC (real size). Auto-hide after 5s, paused on hover. Clicking × closes only.
- Old saved `notificationStyle` values must not break anything.

Run `node --check` on every js file. Report in under 15 lines.
