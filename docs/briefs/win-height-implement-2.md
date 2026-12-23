# Brief: grow the window BEFORE navigating, as the spike does

The implementation in `PanelWindow.xaml.cs` (commit 66e8fd9) resizes after the incoming page's `Loaded`. The spike mode Neel chose (`spikes/height/Panel.cs`, mode 2, `Navigate`/`Back`) resizes a taller window first and only then calls `Frame.Navigate`/`GoBack`. On Main -> Settings the app therefore looks like the old behaviour. Make the app match the spike for all routes, above all Main <-> Settings, including the first visit to Settings and Back.

- You need the destination height before navigating. Choose the simplest reliable way (the spike measures pages once in a hidden live host and caches; real pages take a `PanelPageContext` and may subscribe to events, so check side effects; a per-route cache of measured heights with a safe first-visit answer is another option). Explain the choice in the report.
- If the estimate is slightly off, correct it after load without a visible second jump where possible (never shrink mid-transition).
- Do not measure or call `UpdateLayout` inside `SizeChanged` or other layout callbacks; that crashed the spike.
- Keep: bottom edge fixed, shrink after transition, `userSize` untouched, animations-off immediate.

Only edit `windows/LittleHearts` and the report `docs/briefs/win-height-implement-report.md`. Build to a separate output folder if the exe is locked: `dotnet build windows/LittleHearts -p:Platform=x64 -p:RestoreIgnoreFailedSources=true -o <temp folder>`. You cannot launch the app.
