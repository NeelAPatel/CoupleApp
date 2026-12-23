# Brief: build the approved animations into the widget

Work only in this worktree, in `windows/widbar/`. Still dummy data. Do not commit, deploy or register.

**The reference is `mockup/widbar-motion/index.html`** (approved by Neel, with heart 03 and whoosh 11). Read its script for timings and order. Rebuild it natively in WinUI 3 (Composition or XAML animations; no web view, no timers where an animation can do it). Check Microsoft Learn / Context7 for API limits (for example whether the easing `cubic-bezier(.65,-.15,.25,1)` with a control point outside 0..1 is allowed in Composition).

## Behaviour
- **Viewing tiers** (replace the current three styles; settings ComboBox): "Show message" (default; heart and message animation), "Icon only" (heart animation only; no mail, no text), "None" (avatar only; never a heart or text).
- **New message:** plain pastel heart 🩷 (no pill, no InfoBadge) grows from the bottom-left of the badge on the avatar's top-right, with a soft overshoot. Then ✉️ flies left to right with slight anticipation and the text appears **only where the mail has already passed** (text clip edge pinned to the mail's centre: same easing, same distance). Then, if too long, it scrolls once and trims with "…". It scrolls again on hover.
- **Unread:** heart pulses 5 times at most, then stays still.
- **New message while unread:** old text fades out quickly, then the whole sequence restarts and reveals the new text.
- **Opening the flyout** marks read: heart goes. New setting "Hide text after reading" (ToggleSwitch, default on) also removes the text, leaving only the avatar; the widget width shrinks to fit (`RequestPreviewRefresh`).
- "Test new message" alternates between long and short dummy messages. Sending a reply must not trigger the arrival animation.
- The avatar is the partner's chosen emoji and varies: keep it one field (dummy 🐻), and nothing may depend on which emoji it is.
- Windows "Animation effects" off: show the final state, no motion.

## Robustness
- One sequence at a time; any new event cancels the previous one cleanly (no stale completions).
- Survive the preview being recreated, hidden/shown, unloaded, or the width changing mid-animation. Start the sequence only once the element is loaded and measured.
- **No exception may escape** any callback: WidBar disables a widget after 3 crashes.
- The settings live preview shows the chosen tier and reuses the same preview code.

Stock WinUI and WidBar first; list anything custom. Keep it small; splitting the preview into its own class is fine.
Done: x64 Release `msbuild` (command in `deploy.ps1`; if the sandbox blocks it, say so and at least check the C# compiles). Append a few bullets to `docs/briefs/widbar-template-report.md`.

## Second run: implement it
The first run stopped after reading, with no files changed. Write the code this time; do not stop to resolve open questions.
- Easing: don't research further. Composition cubic-bezier with y control points clamped to 0..1, plus explicit keyframes for the small anticipation (mail dips back a few px first) and the heart overshoot (scale 0 → 1.35 → 1). Apply identical keyframes to the mail offset and the text clip.
- Text reveal: a Composition `InsetClip` on the text's visual (`ElementCompositionPreview`), animating `RightInset`; XAML Storyboard if you prefer, as long as the two stay locked together.
- Put the preview in `WidgetPreview.cs` and use it for both taskbar and settings. Completion via `CompositionScopedBatch` or `Storyboard.Completed`, with a sequence number to ignore stale ones.
