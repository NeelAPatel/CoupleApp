# Brief: Windows emoji pick, first try must work, no flash or shift

Follow-up to `about-you-emoji.md`. Change `windows/` only plus your report. Do not commit, switch branch, merge or push. Small change, documented APIs; check Microsoft docs.

## User's hand test
"emoji changed but first click somehow got eaten up or whatever. The app window or contents flashed or something and then i had to try again. The contents also shifted up for some reason."
"mac: worked first try. Click to open, select emoji, shows up on selecting -> close emoji panel and continue as you were."

Wanted on Windows: the same. One click opens the panel, the first pick lands, the panel closes, nothing moves.

## Log of that run
    15:02.96 focus=True, show=True, GotFocus
    15:04.95 LostFocus focusedElement=Button      (no TextChanged; user then clicked the avatar again)
    15:05.20 focus=True, show=True, GotFocus
    15:06.64 TextChanged length=2                 (works)
    15:06.65 LostFocus focusedElement=TextBox

No window deactivation during the pick, and no resize logging.

## Likely causes to check (not proven)
- Showing the collapsed TextBox changes content height, so the panel window resizes and moves (the flash and the shift).
- `TryShow` is queued before the newly visible TextBox is laid out and focused, so the first panel is not connected to it.
Fix direction: the field must take no new space (for example, always reserve its slot, or swap it with the "Click to change emoji" line at the same height), and `TryShow` only after the box is loaded, laid out and really focused. After a valid emoji, close the panel with `CoreInputView.TryHide()` and leave the window as it was. Also make sure the same picker works on both Settings editors.

## Done
Core tests pass, app builds. The user's test instance is running: stop no process, build into a separate folder under the worktree and delete it afterwards. Do not run `run-test.ps1`. Write `docs/briefs/about-you-emoji-2-report.md`, short: cause, fix, verified, not verified.
