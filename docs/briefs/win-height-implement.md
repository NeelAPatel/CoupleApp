# Brief: "one timed snap" page height in Little Hearts

Neel tried `spikes/height` and picked mode 2. Put that behaviour into `windows/LittleHearts`. Smallest change that works; change nothing else.

## Behaviour on page navigation (forward, back, and state-driven)
- New page **taller**: resize the window before the page transition is seen (as soon as the incoming page can be measured correctly, e.g. its `Loaded`; a page not in the live tree measures short).
- New page **shorter**: let the transition finish, then resize once.
- Bottom edge stays put. A newer navigation cancels a pending shrink.
- Windows "animation effects" off: resize immediately.
- Same-page changes (notices, async content, search) keep resizing as today, but must not undo a pending shrink mid-transition.
- A user-resized panel (`userSize`) is left alone, as today. Opening the panel (`ResizeAndPosition`) is unchanged.

Frame gives no transition-finished event that we know of; if you find a real one, use it, otherwise a documented wait matching the transition's duration. Say which in the report. Watch out: page `Content` measured before templates apply is short, and `SizeChanged` fires during layout (don't call `UpdateLayout` or change the tree inside it; that crashed the spike).

Build with `dotnet build -p:Platform=x64 -p:RestoreIgnoreFailedSources=true` and run the existing Core tests. You cannot launch the app; Claude will. Write `docs/briefs/win-height-implement-report.md`, short and plain.
