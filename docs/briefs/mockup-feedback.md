# Mockup feedback round (changes to `mockup/` only; no dependencies; do not start a server or run git)

Read `mockup/` first. Keep existing behavior unless changed below. The CSS is on one line: append or edit carefully.

1. Presence, both sides. In the panel replace the single status line with two indicators: `● Server online/offline` and a heart for the partner: filled and coloured with "Partner online", grey outline with "Partner offline". While the server is offline, partner state shows "unknown". Add a demo control "Take server offline / Bring server online". While the server or the receiver is offline, messages wait and deliver (with animation and notification) on reconnect.

2. Notification style, a per-side setting in Settings: `Off`, `Native`, `Custom`. Defaults: Mac `Off` (menu bar only), Windows `Native`. The menu bar animation / tray badge always happen regardless.
   - `Native`: looks like the OS's own banner, clearly different from our design. Windows 11: bottom right above the taskbar, app name "Little Heart", title and body, X. macOS: top right under the menu bar, grey translucent rounded banner. No reply buttons, no custom colours. No click action beyond closing with X (the real app may not get click events). Auto-hides.
   - `Custom`: our own small bubble, same component on both sides (Mac top right, Windows bottom right). About 250px wide: 30px avatar, message (max 2 lines), small time. No header, no status, no always-visible buttons. Hovering or keyboard-focusing the message row reveals small `Reply` and `×` buttons without the bubble changing size. `×` dismisses the bubble only; it does not clear the message. Reply opens the panel with the composer. Auto-hides after 8s, paused while hovered or focused. Keep the gentle heart animation and `data-theme` / `.accessory-slot` hooks.
   No bubble if that side's panel is already open.
3. Remove the old large Windows toast.

Run `node --check` on every js file. Report in under 15 lines.
