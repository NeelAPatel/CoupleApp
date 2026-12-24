# Settings reorganisation, Mac half: report

| Check | Result |
|---|---|
| swift build | Passed |
| swift test | 34 run, 0 failures, 1 skipped (needs a relay) |
| Each tab and both profile editors | Checked by screenshot (dark, paired, made-up data) |
| Repeated tab switching | No crash |

Six toolbar tabs (`NSTabViewController`) replace the scrolling page; the window resizes to each tab. Profile editors swap in inside the Us tab (no Back button; Cancel and Save close them).

Differences from Windows: tabs instead of expanders, no Background setting on the Mac, Notifications is a switch row.

Not checked: clicking through by hand, the emoji picker, light theme.

Codex (luna, high) wrote it; its compile errors, layout and a resize crash were fixed afterwards.
