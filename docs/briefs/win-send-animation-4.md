# Send animation: the new message box must slide and fade in from the bottom

Neel tried it (Direct, Message box source): the composer TextBox appears to snap into view after the previous one has flown into the bubble. Wanted: the new, empty box visibly slides up from below while fading in.

In `windows/LittleHearts/Views/PairedView.xaml(.cs)`, `AnimateSendAsync`. Likely cause, to confirm against Microsoft docs: a connected animation hides its source element until it finishes, so the `PopInThemeAnimation` started right after `TryStart` plays while the box is invisible (its 18px offset is also very small). Fix so the whole entrance is seen:
- Start the entrance when the flight has finished with the source (e.g. on `ConnectedAnimation.Completed`, with a short fallback), and keep the box invisible until then so it never flashes first. If there is a clean built-in way to overlap it with the flight without using the hidden element, that is fine too.
- Slide from about the box's own height and fade, built-in WinUI animations only. Note two storyboard animations on one element must not both drive Opacity (that threw last time).
- The box stays focused and typeable. Restore it fully on every path: failure, `TryStart` false, rapid repeat sends, animations off.
- Change nothing else.

Build with `dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64 -o .tmp-build` and delete `.tmp-build` afterwards (the app may be running). Do not launch the app and do not commit. Append a two-line "Round 4" note to docs/briefs/win-send-animation-report.md.

## Review of your change: it still cannot be seen
`composerEntrance.Begin()` is followed at once by the `finally` block, which calls `composerEntrance?.Stop()` and restores opacity and transform. The entrance is cancelled in the same tick, so the box still snaps in. (This exact bug was fixed once before.) Fix:
- Move the wait-for-flight, `Begin`, and cleanup-on-`Completed` into a separate fire-and-forget method, so `finally` does not stop a started entrance and the network send is not delayed by it.
- `finally` restores the composer only when that method was not started (failure, `TryStart` false).
- At the start of a new send, stop any entrance and hard-restore `Opacity = 1`, `RenderTransform = null` (do not capture the current values, they may be mid-animation). A superseded waiting method must do nothing.
- The fallback wait must be longer than a Gravity or Basic flight (about 600 ms), since `Completed` is what normally ends the wait.
