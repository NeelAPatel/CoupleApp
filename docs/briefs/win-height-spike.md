# Brief: spike app for height changes between pages

Read `docs/briefs/win-height-research-report.md` first. Build a small separate WinUI 3 app in `spikes/height/` (unpackaged, same .NET and Windows App SDK versions and the same self-contained settings as `windows/LittleHearts`, so no new downloads). Change nothing under `windows/`. Throwaway code: simple beats tidy.

## What it shows
- A panel like Little Hearts: same width, anchored to the bottom right above the taskbar, same backdrop, title bar and corner style as `PanelWindow.xaml.cs`, resized with the same work-area and DPI rules.
- Pages with realistic content and heights: **Main** (short), **Settings** (much taller, with an About expander), **Pick avatar** (middle height, with a search box that changes the number of results). Navigate with `Frame` and the same transitions as the real app (slide, drill-in, `GoBack`).
- The window stays open when it loses focus, except in mode 3 (see below), so it is easy to hand test. Always on top.
- A separate small normal "controls" window: radio buttons to pick the mode live, a "slow motion" checkbox (4x durations we control), and one line saying what the chosen mode does.

## Modes
1. **Today:** what the app does now (measure after layout, one `MoveAndResize` mid-transition).
2. **One timed snap:** measure the destination first; growing: resize, then start the transition; shrinking: run the transition, resize after it completes.
3. **Animated panel:** real window stays at the maximum height and fully transparent; an inner rounded panel with `SystemBackdropElement` animates its height, anchored to the bottom, using composition or XAML animation with the Fluent standard duration and easing. Also: clicks on the empty transparent area must reach the app underneath if a supported way exists, and close the panel as click-outside would. If something cannot be done, say so in the report; do not fake it.
4. **Animated real window:** `MoveAndResize` once per rendered frame (`CompositionTarget.Rendering`, not a timer), bottom edge fixed, same duration and easing as the page transition. Content is laid out at the destination size up front and aligned so it does not reflow or jump during the animation.

All modes: an interrupted navigation retargets cleanly from the current height; Windows "animation effects" off means instant resize.

## Check
Build it (`dotnet build -p:Platform=x64`, or whatever the real app uses). Write `docs/briefs/win-height-spike-report.md`: how to run it (one PowerShell command), per mode what is Microsoft-provided and what is custom, what you could not do, build result. Short, plain words. Do not judge smoothness.
