# Task: clickable localhost mockup of a "miss you" couples app

Build a MOCKUP only, not the real app. No Tauri, no npm dependencies, no external fonts, CDNs or network calls.
Write only inside `mockup/`. Do not start any long-running process (Claude starts the server).

## Files
- `mockup/serve.mjs`: tiny Node static server (built-ins only), binds 127.0.0.1:4173, no path traversal.
- `mockup/index.html`, `mockup/css/*.css`, `mockup/js/*.js` (ES modules, split by concern, each file small).
- `mockup/README.md`: how to run and a 5-step demo script.

## Page layout
Two simulated computers side by side (stack under ~1100px): "His Mac" and "Her Windows PC". Either can send and receive.
A slim "demo controls" strip, visually separate from the fake OS: Skip ahead 24h, Restart both apps, Toggle partner offline (per side), Reset demo.

## Pairing (in each app window)
- Unpaired: "Create code" (shows a one-time code like `LOVE-7Q2M`, expires in 10 minutes) or "Enter code".
- Exactly one partner. A paired app offers no way to add another; it only offers "Unlink" (with an in-page confirm), which unlinks both sides and clears messages.
- Wrong, expired or used codes show a plain error. You cannot enter your own code.
- Start unpaired, plus a demo-control shortcut "Pair instantly".

## Messages
- Limit 150 characters, live counter, emoji supported (count by grapheme with Intl.Segmenter). Include a small emoji quick row. Enter sends; empty cannot send.
- The receiver keeps only the latest message. It persists until the receiver clears it, or their auto-clear timer expires. Timer options: Never (default), 10 sec (demo), 1 hour, 8 hours, 24 hours.
- Offline partner: the message is held and delivered when they come back; sender sees "waiting", then "delivered".
- State persists in localStorage, so page reload and "Restart both apps" keep the pairing and reconnect automatically (show a brief "connecting…" then connected).

## Mac side
- Fake macOS desktop with a top menu bar holding other neighbour icons and a clock.
- Our menu bar item: circle avatar + message text, single line, truncated with ellipsis around 32 characters. No message: a small heart icon only.
- Click opens a dropdown panel. Message section is a 2x2 grid: avatar in column 1 spanning both rows; message string row 1 col 2 (full text, wraps); timestamp row 2 col 2. Below: "Send a message" button that expands a composer; "Clear"; a settings area with avatar picker, auto-clear timer, Unlink.
- Avatar picker: each person chooses the picture that represents their partner on their own computer. Offer image upload (downscale to 128px, keep as data URL) and a few built-in emoji avatars.
- New-message animation in the menu bar itself: cute and minimal (avatar pop/bounce, one or two small hearts floating, message sliding in), about 1.5 s. Restrict it to effects a real menu bar item could do by swapping icon frames and text: it must stay within the 22px menu bar height.

## Windows side
- Fake Windows 11 desktop with bottom taskbar, tray area and clock.
- Tray icon: heart-themed app icon at 16-20px. It gets a small heart badge in the corner when a message was received within the past 24 hours (of the mock clock), even if cleared. "Skip ahead 24h" removes it.
- New message: custom toast popup slides up above the tray (not an OS notification): avatar, message, timestamp, Reply, Clear, close (X hides but does not clear). Gentle heart animation. It hides after ~8 s unless hovered.
- Clicking the tray icon opens the same popup in full form with the message section, composer and settings.
- Theme hook: all popup colours, border, background via CSS custom properties on a `data-theme` attribute, plus an empty `.accessory-slot` element. Ship only the default theme. Do not build themes or accessories.

## Quality bar
Clean, minimal, a little cute. No emoji-heavy chrome. Respect `prefers-reduced-motion`. Keyboard usable, Escape closes panels.
Render user text with textContent only, never innerHTML.
The mock relay should be one module (`js/relay.js`) with a small message protocol, so it reads like the future server.

## Verify before finishing
Run `node --check` on every .js/.mjs file. Report: files written, what you verified, anything you skipped. Keep the report under 25 lines.
