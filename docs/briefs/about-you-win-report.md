# Windows About you: result (checked by Claude after the Codex run)

- Two screens: fixed. About you embeds the picker the profile editors use; the separate picker page is removed. Settings keeps its remove-emoji control and partner default switch.
- Avatar choice could be reverted by a later client update: fixed (stale draft removed).
- Panel API: `CoreInputView.TryShow(Emoji)` replaces the simulated Win+. keys. Works in this unpackaged app ([docs](https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.core.coreinputview.tryshow)).
- Panel position: the hidden input now sits at the top of the avatar, so the panel opens just above it.
- Panel closing after a pick: NOT possible here. Tried after an inserted emoji: `CoreInputView.TryHide` (at once and after 400 ms), `TryHidePrimaryView`, `TryShow(Default)`+`TryHide`, `InputPane.TryHide`, moving focus, disabling the input, removing the input. The calls report success; the panel stays. Kept the system panel (decision: no custom picker); the user closes it.
- Two clicks to edit: not reproduced or fixed.
- Continue/Skip: both go to the same navigation. Skip checked in the running app before pairing; the paired flow is untested.
- Test launcher `run-test.ps1`: own `about-you` profile, moved aside on each run; name prefilled `Win@about-you` (Debug builds only). Starts unlinked; About you appears after pairing.
- Not checked: picking by hand in the panel, pairing, Settings and partner profile in the running app.
