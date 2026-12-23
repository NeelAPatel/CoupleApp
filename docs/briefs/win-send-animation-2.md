# Send animation: fix three problems (read the diff of the previous run first)

In `windows/LittleHearts/Views/PairedView.xaml(.cs)`, method `AnimateSendAsync`:
1. The old timestamp/status never visibly fades: opacity goes 0 then 1 in one layout pass. When a sent row is already showing (and animations are on), set `SentMetadata.Opacity = 0`, await the 150 ms transition BEFORE swapping in the new values, then set it to 1. Nothing else may overwrite the old values during that wait (`Update()` can run from client events).
2. The source is never rendered before it is removed: the overlay is made visible, snapshotted and collapsed in one tick, which is the likely reason the old version faded mid-flight. Check Microsoft's ConnectedAnimation guidance, then give the overlay/destination a rendered frame where needed (for example await the next `CompositionTarget.Rendered`), keeping `TryStart` well within the prepared animation's timeout. Destination must not flash before the flight arrives.
3. While awaiting, Enter/Send must not double-send, typed text must not be lost, and `sending` state stays correct.
Also: align `ComposerOverlay` with the TextBox's real text position (use the TextBox's `Padding` and border, not the hard-coded margin), and let the sent row's AddDelete/Reposition transitions not fight the flight on the first send.

Build (`dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64`) and test (`dotnet test windows/LittleHearts.Core.Tests`). Do not commit or launch the app. Append a short "Round 2" section to docs/briefs/win-send-animation-report.md.
