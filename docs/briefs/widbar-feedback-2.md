# WidBar widget: arrival order and fades

Edit only `windows/widbar/WidBarWidget1.ExtensionApp/WidgetPreview.cs`. Do not build or commit (Claude builds).

Neel's bug: the new text is visible first, disappears, then the envelope pops in, whooshes, and pops out.

Required order:
1. The message currently on screen (only if one was really visible, not merely stored) fades out.
2. New envelope slides in from the left while fading in (about 250 ms).
3. Envelope whooshes left to right, revealing the new text behind it (keep current timing and easing).
4. Envelope fades out (about 250 ms), no sudden disappearance. Then scroll and heart pulse as now.

The new text must never be visible before the envelope passes over it. Known causes: `Start` sets `words.Text = current` unclipped before the 350 ms heart animation; `SetState` falls back to `Render()` (full text) when the preview has no width yet although an arrival is pending. Also check the restart in `SizeChanged` (slot grows 56 to 188 during an arrival).

Keep: heart pop, reduced-motion path (`ui.AnimationsEnabled`), generation cancellation, and `Cancel()` restoring every visual (opacity, clip, translation). Note `Translation` must be enabled before stopping or animating it, and a stopped animation leaves its last value.

Reply with a five-line summary; no report file.
