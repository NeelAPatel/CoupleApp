# Brief: a local gallery of widget animation options

Write only `mockup/widbar-motion/index.html` (one self-contained file, no dependencies, no network). Do not touch app or widget code. Do not commit. This is a throwaway picker; the winners get rebuilt in WinUI 3.

Show a grid of numbered variations, each on a mock Windows 11 dark taskbar slot (48px high, with a light-theme switch), looping with a Replay button, and a large 4x view beside the true size. Each card: number, name, one line, timings, and the WinUI 3 way to build it (stock or Composition API, cite nothing you have not checked).

Sections:
1. **Heart badge on the top-right of a round emoji avatar (bear).** Neel's wish: it blows up from the bottom-left corner of the badge area, as if the avatar spawns a heart, then pulses. 6+ variations of spawn plus pulse, including a plain pastel heart with no pill background, pill/InfoBadge style, a soft overshoot, a heartbeat double-pulse, small trailing hearts. Pulse continues until "opened" (click to clear).
2. **Text marquee** for a long message in a fixed-width slot (avatar plus text). 3+ variations: continuous scroll, pause-then-scroll, scroll once then trim with ellipsis; edge fade.
3. **New message:** a mail icon whooshes left to right across the slot, revealing the message behind it. 3+ variations.

Use only transforms, opacity and clipping (things Composition can do). Follow Windows 11 motion durations and easing. Honour `prefers-reduced-motion` with a toggle. Inline SVG icons in the Fluent style.
