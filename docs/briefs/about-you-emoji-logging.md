# Brief: thorough diagnostic logging for the avatar first click (no fix)

First click on the avatar (`Views/AvatarPickerView.cs`, Win+period via SendInput) shows the Windows emoji panel for a fraction of a second and it disappears; the second click works. Add logging only. Do not change behaviour, do not fix. Change `windows/` only. Do not commit, switch branch or push.

DEBUG builds only, append to `emoji-debug.log` in the running profile's folder (next to `app.log`), one helper, millisecond timestamps, swallow IO errors, never log typed text or names (lengths and type names only):
- avatar/pencil button: PointerPressed, PointerReleased, Click, GotFocus, LostFocus
- every step of the click handler; `input.Focus` result; dispatcher callback start; `SendInput` return value and last error; physical state of Win, period and mouse button (`GetAsyncKeyState`) just before sending
- hidden input: GotFocus, LostFocus (with the new focused element), TextChanged length, composition started/ended
- `FocusManager` GotFocus/LostFocus for the window (element type and automation name only for buttons)
- panel window: Activated state, visibility, deactivation timer start/tick/decision, `EmojiPanelOpen` every time it changes, size or position changes, page navigation
- for 5 seconds after a click: every change of the foreground window (`GetForegroundWindow`), sampled about every 30 ms or by `SetWinEventHook`, with its process name and window class

App builds and Core tests pass. A copy of the app may be running: stop no process; build into a separate folder under the worktree if the normal output is locked. Do not run `run-test.ps1`.
