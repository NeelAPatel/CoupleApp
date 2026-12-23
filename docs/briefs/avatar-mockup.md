# Brief: avatar and nickname mockup

Build a clickable prototype of the flow in `docs/avatar-plan.md`. Read that file first. Mockup only: do not touch `windows/`, `macos/`, `server/`, `shared/`, or the existing mockup files.

## Files
Create `mockup/ui-v2/avatars.html`, `avatars.js`, `avatars.css`. Reuse, by import/link, `controls.js`, `fluent.js`, `mac.css`, `win.css`, `shell.css` so it looks like `index.html` (libraries per `docs/design-libraries.md`). Keep it small: about 200 lines of JS at most.

## Page
Two panels side by side: "Neel's Mac" (Mac style) and "Sam's Windows" (Windows style). Each panel has views:
1. Paired main: header with partner's avatar, nickname, gear (dot when there is a notice); one partner bubble; reply box with Send.
2. Settings: a Partner section on top: optional notice row, then two equal columns (partner left, "You" right). Large round avatar with pencil (Mac: badge on the bottom-right corner; Windows: borderless pencil button to the right, avatar stays centred), name below that wraps freely (`overflow-wrap:anywhere`), nickname edit button under the partner, small caption saying whose choice is showing. Then a short plain list of other settings rows (static).
3. Setup ("after pairing"): the same two-column block, nickname text field, Skip (left) and Continue (right).
4. Picker: emoji grid. For your own avatar, first row "Use Sam's pick 🦊" (partner's name and their pick).

State and rules exactly as in the plan. Changes reach the other panel only when that person presses Send (show a small hint "Changes reach Sam with your next message" in Settings while unsent).

Demo controls above the panels: theme (System/Light/Dark), layout of the two-column block (Side by side / Stacked, stacked = one above the other with names below each), "Use long names" (nicknames of about 40 characters), jump to Setup, Reset. No persistence.

## Check
Serve with `python -m http.server 8771` from `mockup/ui-v2/` and load `avatars.html` in headless Chromium if available; launch it with `--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill`. Run at least `node --check` on the JS. Stop any server you start.

## Report
Write `docs/briefs/avatar-mockup-report.md`, under 20 lines: files, what was checked and how, anything not done. Do not commit.
