# Brief: UI redesign mockup (Mac + Windows)

Build a clickable static mockup in `mockup/ui-v2/`. Touch nothing outside that folder. Do not read or change app code beyond what you need to understand today's screens. Do not commit.

## Files
`mockup/ui-v2/index.html` plus its own CSS/JS. Must work when served by `python -m http.server` from that folder, with no build step or npm install.

## Page
- macOS and Windows 11 versions side by side (stacked on narrow screens), each on a plausible desktop strip: Mac menu bar with the item and popover; Windows taskbar tray with the flyout.
- One toolbar controls both at once: theme (System / Light / Dark) and screen.
- **Same layout, order, labels and sizes of content on both.** Only the platform styling differs.
- Panel width about 360px. Height follows content.

## Platform looks
- Windows: WinUI 3 / Fluent 2. Prefer `@fluentui/web-components` (ESM from a CDN, with its tokens for light/dark) for buttons, switches, inputs, dropdown, dialog and menu; check its current API before using it. Acrylic background, Segoe UI Variable, Segoe Fluent Icons (font stack fallback), 8px window corners, 4px control corners, system accent blue replaced by the app's pink (#BC718C light, #D782A2 dark).
- Mac: macOS 26 Liquid Glass as SwiftUI would render it: translucent blurred popover with arrow, SF system font, capsule glass buttons, SwiftUI-style switches, segmented control and menus. Hand-written CSS; inline SVG icons.
- No invented brand logos. Controls must be aligned on a consistent grid with consistent button heights.

## Screens (all on both platforms)
1. **Main**: only these. Header: partner avatar emoji with an online/offline dot, settings gear. Partner's last message, large, with "2 min ago" and a small × to clear. Reply box and Send. Enter sends, Shift+Enter is a new line. Counter appears only from 120/150. Sending shows "Sending…" then "Sent".
2. **Main, empty**: "No message yet".
3. **Main, partner offline** and **server offline** (a status line appears only when something is wrong). Offline text must say only the latest message is kept.
4. **Settings** (replaces the panel content, Back button): avatar (emoji grid + "More…" for the system emoji picker), Theme (System/Light/Dark segmented control, actually works), Notifications on/off, Hide message text, Sound, Full quiet (switches), Auto-clear (Never/1/8/24 hours dropdown), Start at login, Support ID (ABC-123) with Copy, Send log, Unlink, Quit.
5. **Unlink confirm** dialog: "Unlinking can't be undone. You'd have to pair again."
6. **Unpaired**: Create code / Enter code, settings gear (settings then omit the pairing-only items).
7. **Your code**: code, Copy, New code, Cancel, live 10-minute countdown.
8. **Enter code**: six single-character boxes with paste support, Connect, Back.
9. **Compare emoji**: four emoji, "They match" / "They don't match".
10. **Right-click menu** on the tray icon / menu bar item: Open, Settings, Quit, styled as a WinUI MenuFlyout / macOS menu.

Buttons inside the panels navigate between screens. Keep in-app text short. No real names, messages with names, or real IDs (the repo is public).

## Check before reporting
Open the page in headless Chromium if you can (launch flag `--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill`); otherwise at least syntax-check the JS. Report in under 20 lines: files, CDN dependencies, what you could not verify.
