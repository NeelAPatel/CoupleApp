# Brief: Windows emoji panel closes on the first click (third try)

Read `about-you-emoji-report.md` and `about-you-emoji-2-report.md`; two fixes have missed. You own diagnosis, fix, build and test. Change `windows/` and your report only. Do not commit, switch branch, merge or push (Claude does that). Do not send input to the user's mouse, keyboard or screen. Stop no process.

## User's words
"First click quickly shows emoji panel in a flash and disappears. Second click works fine."
Ideas from the user: something eats the interaction (window thinks it is not active?), or too much custom code here conflicts with itself, or whatever you find.

Wanted: one click opens the panel and it stays, pick, panel gone, nothing flashes or moves. Every avatar picker (About you, both Settings editors).

## Latest log (05c7bb9)
    22:00.75 Panel activation=CodeActivated visible=True emojiPanelOpen=False
    22:13.81 AvatarPicker focus=True ; show=True focused=True ; GotFocus
    22:15.66 Panel activation=Deactivated visible=True emojiPanelOpen=True
    22:15.67 AvatarPicker LostFocus focusedElement=TextBox
    22:15.73 Panel deactivation timer visible=True keepOpen=True emojiPanelOpen=True
    22:56.83 Panel activation=CodeActivated visible=True emojiPanelOpen=True
    22:56.83 AvatarPicker GotFocus ; LostFocus focusedElement=Button
    22:56.94 AvatarPicker focus=True ; show=True focused=True ; GotFocus
(This test profile runs with keepOpen=True, so the tray panel did not hide. No pick was logged.)

## Do this
1. Look up how Microsoft documents opening the emoji panel for a text input (`CoreInputView.TryShow`, any HWND or interop requirements for desktop WinUI 3, known first-show issues). Cite what you use.
2. List every piece of custom code around the avatar click and panel: transparent or overlaid TextBox, DispatcherQueue deferral, focus calls, `EmojiPanelOpen`, `TryHide`, deactivation timer, activation handling, `AvatarEditor` hover or pencil buttons that take focus. Say for each: keep or delete, and why. Delete what is not needed; keep the smallest built-in path. Git history before `f1cbcf8` shows the earlier picker; compare.
3. Fix. If a plain visible TextBox or a documented alternative is the only reliable way, do the smallest one that does not move the layout, and say so.
4. Keep the short debug logging, adding what would settle the cause if it is still unproven.

## Done
Core tests pass, app builds into a separate folder under the worktree (the user's copy is running); delete it if allowed. Do not run `run-test.ps1`. Write `docs/briefs/about-you-emoji-3-report.md`, short: cause (proven or likely), code removed, verified, not verified.
