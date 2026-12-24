# Emoji picker report

**Cause:** The recorded run shows the hidden input lost focus without receiving text. It does not establish what took focus, whether the tray window deactivated or hid, or whether the invisible input itself prevented insertion. The deactivation timer suppresses hiding while `EmojiPanelOpen` is true, but activation resets that flag; the existing log cannot establish the sequence.

**Fix:** Clicking the avatar reveals and focuses a small, editable emoji field before opening the Windows emoji panel. This gives text services a visible, hit-testable text target and lets the user click it again if focus moves. The field closes after a valid selection. The shared picker covers About you and both Settings editors. Added focused-element, window activation and timer diagnostics without recording text. Microsoft documents [TextBox as an editable text input](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/text-box).

**Verified:** Windows app build succeeded using a separate output folder. Core tests: 49 passed, 8 relay tests skipped. NuGet vulnerability metadata was unavailable. An initial test run with relocated artifacts failed because the tests locate shared vectors relative to their output; the standard test output passed.

**Not verified:** Interactive emoji insertion, focus behavior and tray-window behavior have not been tested in a running app. The root cause and effectiveness of the fix remain unproven until then.

**Try by hand:** On About you and each Settings editor, click the avatar, choose an emoji from the Windows panel, and confirm the avatar changes and persists. If it does not, click the visible field and try again; inspect `emoji-debug.log` for focus, activation and timer entries.
