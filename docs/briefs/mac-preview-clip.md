# Stop Mac animation previews clipping

## Problem
Settings > Animations: preview tiles (78 pt high, about 122-160 pt wide) cut off parts of some
animations during the hover loop. Heart spray and confetti are cut at the bottom; others may be too.
Cause: `AnimationArtwork` (macos/Sources/CoupleApp/Animations.swift) draws in the live overlay's
point coordinates (320x250), and `AnimationTile` (AnimationsSettingsView.swift) gives it a much smaller canvas.

## Change
Fit the whole animation inside the tile, natively. In the preview only, scale the `GraphicsContext`
(uniformly, centred, never above 1x) so that each style's full extent over its whole duration fits
the canvas, in both width and height. Derive each style's extent from its drawing code (include
heart sizes, overshoot of `back`, stroke widths, shadows). Give the drawing a logical canvas size
that matches that extent, so code using `size` (confetti, ripple, peek) behaves.

- Check all nine styles, plus the reduce-motion heart.
- Peek emerging from under the top bar edge is intended; keep that.
- Ripple rings should not be cut in the preview.
- The live overlay must look exactly as before.
- Keep it small. No new files unless needed. Do not touch any other screen, `windows/`, or git.

## Check
`cd macos && swift build --disable-sandbox` and `swift test --disable-sandbox` must pass.
Report what you changed and the extent used for each style.
