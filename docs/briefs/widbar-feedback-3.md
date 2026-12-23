# WidBar widget: marquee styles, repeat, seamless heart

Edit only `windows/widbar/WidBarWidget1.ExtensionApp/MainPlugin.cs` and `WidgetPreview.cs`. Do not build or commit (Claude builds). Write real line breaks in code; never PowerShell escapes like `r`n.

## 1. Scroll styles
New setting `ScrollStyle`, a ComboBox card "Scroll style" (stock `SettingsCard`, Fluent `HeaderIcon`), placed after Width. Applies only to the "Show message" tier.
- `Steady` (default): pause 1 s, constant 40 px/s with linear easing, hold 1.5 s at the end, fade out 200 ms, reset to start, fade in 200 ms. No snap.
- `Soft`: same as Steady, with a short ease in and ease out (about 300 ms each), constant speed between. No long slow tail.
- `Loop`: pause 1 s, then ticker: text leaves on the left and comes round again with a clear gap, constant speed, stops exactly at the start position with no visible jump.
- `Original (deprecated)`: exactly today's behaviour.
After a non-original scroll the text rests at the start with the ellipsis.
Always pass an explicit easing function; the composition default is not linear.

## 2. Repeat
New setting `RepeatScroll` (ToggleSwitch card "Repeat scrolling", description "Scroll long messages again every few seconds", default off). When on: after the arrival (scroll, then heart pulse) keep re-scrolling with a 4 s gap while the text is shown. Only the text moves: no envelope, no heart pop. Must stop on any cancel, state change, hidden preview or unload (use the existing generation counter), and must not run when animations are disabled.

## 3. Heart carries on
When a new message arrives and the heart is already visible, it must not reset to scale 0 or jump to 1. Start from whatever scale it has at that moment (also mid-pulse): bump up to about 1.35 and settle to 1, then pulse 5 times as now. A keyframe animation with no keyframe at 0 starts from the current value; do not write `v.Scale` for a heart that stays visible (today `Cancel()` does). Pop from 0 only when the heart was not visible. The same applies when the arrival restarts because the slot width changed.

Both settings must be saved in the settings JSON, reach the taskbar preview and the settings sample, and be part of the "state unchanged" early return in `SetState`. Changing them must not replay an arrival.

Reply with a short summary of changes and anything unverified; no report file.
