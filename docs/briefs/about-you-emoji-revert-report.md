# About you emoji revert report

- Restored `AvatarPickerView` from `origin/dev`, including its hidden text field, system emoji invocation and focus handling. About you and Settings use the same picker; About you opens it directly from the avatar. Removed emoji debug logging. Dev's panel deactivation guard remains in place. Pairing, Skip and note changes remain.
- Commit `f1cbcf8` added `LITTLEHEARTS_OPEN=1` to the test launcher, preventing outside-click dismissal through `PanelWindow`'s `keepOpen` guard. Removed that setting. The existing emoji-panel guard also delays dismissal while marked open; it matches dev. An externally supplied `LITTLEHEARTS_OPEN=1` still keeps the panel open.
- Verified: core tests passed (49 passed, 8 relay tests skipped); Debug app build succeeded in a separate worktree folder. NuGet vulnerability lookup was unavailable. The build folder remains because cleanup approval was rejected.
- Not verified: interactive picker and outside-click behavior; the running app was not disturbed and `run-test.ps1` was not run. Source alone cannot establish whether the first click on dev flashed.
