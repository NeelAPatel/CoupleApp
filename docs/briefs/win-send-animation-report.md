# Windows send animation report

- Old behavior: the removed implementation used the composer as source and message text as destination. Gravity, clearing in the same frame, clipping, row transitions, and window resizing are possible causes of the observed fade and acceleration; none was established as the root cause in this run.
- Changed: `Preferences.cs`, `ClientLogging.cs`, `SettingsWindow.xaml(.cs)`, and `Views/PairedView.xaml(.cs)` add local choices, connected animation, metadata opacity and privacy-safe diagnostic logging. The temporary composer text overlay is the one custom visual piece.
- Build: `dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64` succeeded, 0 warnings and errors.
- Tests: `dotnet test windows/LittleHearts.Core.Tests` passed 41; 4 relay tests skipped.
- Not verified: the app was not launched, as instructed. Alignment of the overlay, clipping, first send, repeat sends, window resizing, and visual transitions need runtime checks. The metadata opacity is changed to zero and back in the same layout cycle, so an actual fade-out of the previous metadata is not assured. Destination flicker is also not ruled out. The completion log uses a two-second timeout if the animation does not signal completion. These are outstanding limitations, not verified completed behavior.

## Round 2

- Fade existing metadata before replacing it, preserving the row during client updates. Render the text overlay before preparing the flight, hide the destination until start, and suppress row transitions during insertion. Overlay positioning uses composer padding and border.
- Keep the send guard active through the waits and preserve composer edits made during the send. A failed send restores the original text only when the composer is empty.
- Build succeeded with no warnings or errors. Core tests passed: 41 passed, 4 relay tests skipped.
- The app was not launched; visual alignment, the fade and flight remain unverified at runtime. Frame waiting has a 250 ms fallback.

## Checked by Claude in two paired test copies

- `TryStart` returned true for Direct/Typed text, Gravity/Message box and Basic/Typed text; the composer emptied each time.
- Send to animation end: about 0.4 to 0.5 s on replacing a message (includes the 0.15 s fade of the old time).
- How it looks is not checked; that is for Neel.
