# Brief: go back to the emoji picking that works on dev

Three fixes have missed: the emoji panel still closes on the first click, and clicking outside the app no longer dismisses the panel window. Stop guessing. The profile editor on `origin/dev` used the system emoji panel and the user called it perfect.

Change `windows/`, `run-test.ps1` and your report only. Do not commit, switch branch, merge or push. Do not send input to the user's mouse, keyboard or screen. Stop no process.

1. Compare `origin/dev` with this branch (`git diff origin/dev -- windows`, `git show origin/dev:<path>`). Find the dev profile editor's emoji control and all it relies on.
2. Put the emoji picker, its text field, tray deactivation guards and focus handling back to the dev version. Remove `AvatarPickerView`'s custom field, overlay, `TryShow`/`TryHide` and the emoji debug log (`EmojiDebugLog` and its calls) unless dev has them.
3. About you and Settings use that same known-good control the same way dev does. About you still needs one click on the avatar, no extra screen.
4. Keep the unrelated branch work: pairing state reset and code entry clearing, Skip default name and its caption, the "About you" note text, tests.
5. Click-outside dismissal: name the commit on this branch that broke it. `run-test.ps1` sets `LITTLEHEARTS_OPEN=1`, which makes `PanelWindow` keep itself open; remove that line. Check for any other cause in code.
6. From the dev code, can you tell whether the first click there also flashed? Say so if you cannot.

Core tests pass, app builds into a separate folder under the worktree (the user's copy is running); delete it if allowed. Do not run `run-test.ps1`. Write `docs/briefs/about-you-emoji-revert-report.md`, short: what was restored, the dismissal cause and commit, verified, not verified.
