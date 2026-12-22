# Fix round for `mockup/` (same rules as docs/briefs/mockup.md; do not start a server)

Core flows were tested in a browser and work. Fix these:

1. `render()` rebuilds everything, so any event (incoming message, toast timeout, settings change, expiry) closes the open Settings section, drops textarea focus and caret, and erases a half-typed pairing code. Keep that state across renders (or patch only what changed).
2. An incoming message must not close the receiver's open panel or composer. Update it in place. Show the Windows toast only when the Windows panel is closed.
3. A re-render during the 1.5 s new-message animation restarts it. Play it once per message.
4. Windows toast: add an arrival time-out that survives re-renders and pauses on hover.
5. Delivery to a partner who was offline must animate on the receiver exactly like a live one, and only then.
6. Format all files normally (2-space indent, one statement or CSS rule per line, no 1-line files). Split `app.js` into modules by concern (panel, pairing, composer, settings, mac bar, windows tray). Behavior otherwise unchanged.

Run `node --check` on every js file. Report in under 15 lines.
