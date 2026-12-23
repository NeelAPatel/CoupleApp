# Remake `mockup/widbar-motion/index.html` as a state demo (only this file; no commit)

One self-contained file, no dependencies, throwaway. Only transforms, opacity and clipping. Windows 11 motion easing. Fluent-style inline SVG.

## The sequence (the point of the page)
1. **New message (phase 1), in order:** heart spawns on the top-right of the round bear avatar, growing from the badge's bottom-left corner → a mail icon whooshes **left to right** across the slot, the message text is revealed **behind it, left to right** (never visible ahead of the mail) → if the text is too long, it marquees.
2. **Unread (phase 2):** heart pulses **at most 5 times**, then stays static. Long text may marquee.
3. **Opened:** clicking the widget opens a small mock flyout above the taskbar (slides up from the bottom; slides down on dismiss). The heart disappears. With the option "Hide text after reading" (default on), the taskbar shows only the avatar, and the slot shrinks to it. With it off, the text stays.

## Page
- Top: ONE large interactive widget (about 3x, crisp) on a mock dark Windows 11 taskbar, plus the same at true 48px size, always in sync. A step indicator showing which state/step is playing.
- Buttons: "New message", "Open / close", "Slow motion" (0.25x). Toggles: Hide text after reading, long vs short message, light theme, reduced motion (static: heart and text appear, nothing moves).
- Pickers that change the live demo: **Heart** (01 plain pastel heart no background, 02 pill badge, 03 soft overshoot, 04 double beat, 05 small trailing hearts), **Whoosh** (10 quick, 11 soft with slight anticipation, 12 pink trail; make them clearly different), **Marquee** (07 loop, 08 pause then loop, 09 one pass then trim with ellipsis; default 09). Show the current picks as text, e.g. "Picks: 01, 10, 09".
- Plays phase 1 on load.

Drive the sequence with JavaScript and the Web Animations API, one timeline, cancel cleanly on every button press. No global CSS class names that can collide with picker names. If you can run a headless browser, screenshot each step and look (launch Chrome only with `--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill`).

## Neel's decisions (override anything above)
- **Three viewing tiers**, a selector on the page:
  - "Show message" (default): heart animation and the message animation.
  - "Icon only": heart animation only. No mail icon, no text.
  - "None": avatar only. No heart, no message, ever.
- Opening always marks the message read and removes the heart. "Hide text after reading" defaults on.
- Long message: scrolls once after the whoosh, then trims with "…". It scrolls again on hover. So make this the only marquee behaviour: drop the 07/08/09 picker.
- A second message while unread: the mail whooshes left to right and **replaces the old text as it passes** (old text ahead of the mail, new text behind it), and the whole sequence starts over, including heart spawn and the 5 pulses.
