# Brief: Windows, a hand-picked emoji never reaches the avatar

Find the root cause and fix it. Own the whole job: investigate, change `windows/` only (plus your report), build, test. Do not commit, switch branch, merge or push. Keep it small, built-in controls and documented APIs first; check Microsoft docs.

## Evidence
The user picked emoji by hand from the Windows emoji panel; the avatar never changed. `emoji-debug.log` from that run (every entry, repeated four times over two pairings):

    AvatarPicker focus=True
    AvatarPicker show=True focused=True
    AvatarPicker GotFocus
    AvatarPicker LostFocus      (1 to 10 seconds later)

No `AvatarPicker TextChanged` and no name-box TextChanged ever appeared. So the panel opens, the invisible 1x1 `TextBox` in `Views/AvatarPickerView.cs` loses focus, and nothing is inserted.

Consider: what takes focus when the panel is clicked; whether the tray panel window (`PanelWindow.xaml.cs`, `OnActivated`, the deactivation timer, `EmojiPanelOpen` reset on reactivation) deactivates, hides or moves focus; whether text services will insert into a transparent, 1x1, not hit-testable TextBox at all. `TextChanged` never firing with the panel open is the thing to explain. If a different documented arrangement is more reliable (for example a small visible emoji field, or a flyout holding a real TextBox), say why and use the smallest one that keeps the look (avatar with pencil, click opens the emoji panel). Same picker is used on About you and both Settings editors.

If you cannot prove the cause, say so, add the log lines that would settle it (focused element on LostFocus, window activation state), and keep your fix.

## Done
Core tests pass, app builds. A test instance of the user's is running and locks the normal output: do not stop any process; build with a separate output folder under your worktree and delete it afterwards. Do not run `run-test.ps1` (it moves the user's test profile). Write `docs/briefs/about-you-emoji-report.md`, short: cause, fix, verified, not verified, what to try by hand. No personal details or local user paths.
