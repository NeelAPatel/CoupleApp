# Brief: Mac menu bar message animations

Read `CLAUDE.md`, `docs/plan.md`, `docs/handover/mac.md`. Mac only (`macos/`); do not touch Windows, the server or the message format. An older `docs/briefs/mac-code-animations.md` may exist; this brief wins where they differ.

Reference for look and timing: `docs/briefs/mac-animations-demo.js` if present (web canvas mock-up; port its timings, curves, sizes and colours). Do not use web views.

## Styles (all nine, none longer than 1.6 s)
2–3 hearts, Love letter, Heart spray, Confetti rain, Partner peeks, Heartbeat, Landing heart, Ripple, Drawn heart.

## Settings: new "Animations" section
- Grid of style tiles, each with a still picture of that animation (render from the same drawing code at a fixed time).
- Clicking a tile plays a test from the menu bar item.
- A separate tick on each tile puts it in the random set.
- "First message of the day" picker: any style, or None.
- Defaults: first = Love letter; random set = 2–3 hearts, Drawn heart, Landing heart.
- The existing test notification button stays unchanged.

## Selection logic (in CoupleCore, with tests)
- First message received after local midnight uses the picker; the date is remembered across restarts.
- Later messages pick randomly from the ticked set, avoiding an immediate repeat (unless only one is ticked). Nothing ticked: no animation.

## Behaviour
- Independent of the notifications switch.
- Play once per new message ID; never on reconnect replays or on app launch for an old message.
- Skip if the panel is open, or the menu bar item is hidden/offscreen (full screen). A Settings test plays regardless of the panel.
- Reduce Motion: a heart fades in and out, nothing moves.
- Draw in a borderless, transparent, click-through, non-activating panel below the status item that never takes focus, is closed afterwards; nothing running when idle.
- Native only: SwiftUI / Core Animation / CAEmitterLayer, Apple's documented way first. No third-party libraries.
- Partner peeks uses the partner's emoji and must hang fully below the menu bar.
- Heartbeat also pulses around the menu bar item; Landing heart ends at the item (becomes the badge in avatar-only mode).

## Done
- `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --package-path macos` passes (relay integration tests may be skipped).
- `bash macos/build-app.sh` succeeds.
- Do not commit. Do not print or commit keys or signing identity.
- Write a short report to `docs/briefs/mac-animations-report.md`: what changed, what you could not verify.

## Added by Neel (same build)
- No animation in full screen. Do animate with a maximized (green button zoom, not full screen) window. With a notch or crowded menu bar, animate only if the Little Hearts item is actually visible.
- Screen sharing: no public API to detect it, so add no detection and no private API.
- Instead: right-click menu item "Private mode" with a checkmark, remembered across restarts. While on: the menu bar looks like "Avatar only" (no message text, also in tooltip and accessibility label; small heart for a new message), no animations (Settings test tiles still play), and no notification popups. Turning it off restores the previous menu bar setting (do not overwrite it).
