# About you overnight logging report

Implemented opt-in diagnostics (`LITTLEHEARTS_DEBUG=1`) in `windows/LittleHearts/DebugTrace.cs`, initialized after profile selection. Appends UTC millisecond timestamps to the profile's `debug.log`. Disabled runs install no diagnostic event handlers, timers or native hooks. Logs contain event metadata, lengths, types, process/class names and bounds; no input contents, user names, pairing codes or keys.

Instrumented avatar/pencil pointer, click and focus events; hidden-input focus, composition, candidate bounds and text length; FocusManager; picker handler paths, timers, physical mouse/Win state and SendInput results; root Escape (including handled events), navigation, panel activation/visibility/bounds and deactivation decisions. Out-of-context system-wide WinEvent hooks observe foreground/focus/show/hide/cloak/uncloak/destroy for 12 seconds after each picker click, renewed on subsequent clicks. Initial top-level snapshots seed cached metadata for destroy events. Native event codes and native event times are included (event 0 is a snapshot).

Local harness: dot-source `.harness/steps.ps1`. It is ignored via `.gitignore`; never stage it. Loading was verified without launching the app or sending input. Functions:

- `Start-LHApp -Exe <absolute exe path> -Profile <fresh unique profile>` starts with debugging enabled and automatic panel opening disabled; restores caller environment afterward.
- `Open-LHTray` finds and really clicks one visible Little Hearts Explorer tray button. If hidden, call `Open-LHTray -Overflow`, inspect, then `Open-LHTray`. Ambiguous/missing targets fail without clicking.
- `Get-LHRectangle -Name 'Change emoji'` returns visible matching UIA rectangles (avatar and pencil can share a name). Select the intended rectangle explicitly.
- `Invoke-LHClick -X <x> -Y <y>` sends one physical down/up pair, with a 90 ms hold, only for LittleHearts/explorer/TextInputHost. No retry clicks.
- `Save-LHScreenshot -X <x> -Y <y> -Width <w> -Height <h> [-Path <png>]` captures a physical screen rectangle.
- `Set-LHMark -Label before-avatar` writes a safe marker to the profile's `harness.log`; `Get-LHLogSinceMark` returns diagnostic and marker lines since it. The files share UTC timestamp format.

For the next manual run: use a fresh profile, open from the tray, pair and Confirm pair, remain in the same process, mark, then physically click the avatar once. Inspect logs between each step. Use `winapp ui inspect -a <pid> --interactive`, `winapp ui invoke`, `winapp ui get-value PairingCodeText`, and `winapp ui set-value Input` as appropriate for non-avatar steps. Do not relaunch after pairing.

Validation: Windows x64 Debug app build succeeded. Core tests: 49 passed, 8 skipped (relay integration tests), 0 failed. NuGet vulnerability metadata lookup warned NU1900 due to unavailable nuget.org; compilation/tests succeeded using installed dependencies. Harness dot-source and native helper compilation succeeded. No app launch, screen interaction, input injection, commit, branch switch or push was performed. Live behavior and the existing first-click workaround remain unconfirmed.
