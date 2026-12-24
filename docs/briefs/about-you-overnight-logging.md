# Brief: enhanced logging and a step harness for the avatar first click

Problem: on About you, the first click on the avatar shows the Windows emoji panel for a split second, then it disappears; the second click works. The user tests like this: fresh profile, open from the tray, pair (Confirm pair), land on About you in the same process, click the avatar once. `9c7e691` (delay after GotFocus, Escape after a pick) is unconfirmed by the user. Earlier tests relaunched the app after pairing, which is not the user's flow.

There are only two screen-driven runs left, so the logging must answer the question in one. Do not run the app or send input yourself. Do not commit, switch branch or push.

## 1. Logging (keep in the product, off by default)
On only when `LITTLEHEARTS_DEBUG=1`, any build configuration. Append to `debug.log` in the profile folder, millisecond timestamps, one small class, safe from any thread, never throws. Never log message text, names, typed characters, pairing codes or keys (lengths, type names, class names, process names only). Cover:
- pointer pressed/released, Click, focus got/lost on the avatar and pencil buttons and the hidden input; FocusManager focus changes; which path ran in the click handler; every timer start/fire; our SendInput calls with result; physical state of mouse button and Win key at send
- input TextChanged length, text composition and CandidateWindowBoundsChanged events
- panel window activation, visibility, size/move, deactivation timer decisions, `EmojiPanelOpen` changes, navigation, Escape reaching the XAML root
- system-wide `SetWinEventHook` (out of context) for foreground, focus, show, hide, cloaked, uncloaked, destroy of top-level windows, for at least 10 s after each avatar click, with process name, window class and size. The emoji panel is drawn by another process and is cloaked/uncloaked; its real show and hide times are what is missing from earlier logs.
- a way for the harness to add marker lines (writing its own lines to a second file with the same timestamp format is fine)
Zero cost and no hooks when the variable is unset.

## 2. Harness in `.harness/` (never committed)
A PowerShell file of functions, dot-sourced, so each step is one call and the log can be read between steps: start app (profile name, `LITTLEHEARTS_DEBUG=1`), find and really click the tray icon (UI Automation; "Little Hearts" in the notification area or its overflow), find an element's screen rectangle by automation name, really click a point (SendInput mouse, only if the window under the point belongs to LittleHearts, explorer or TextInputHost), screenshot a rectangle, mark the log, return log lines since the last mark. No sleeps longer than needed, no retries that click twice. `winapp` CLI is available (`winapp ui inspect -a <pid> --interactive`, `winapp ui invoke`, `winapp ui get-value PairingCodeText`, `set-value Input`) for steps that do not involve the avatar. A working click snippet: SetProcessDpiAwarenessContext(-4), WindowFromPoint, GetAncestor(h,2), SetCursorPos, mouse_event down, 90 ms, up.

App builds, Core tests pass. Write `docs/briefs/about-you-overnight-logging-report.md`, short.
