# Windows app core report (checked by Claude, 22 December 2026)

Built by Codex (`gpt-6.1-terra` for the core, `gpt-6-luna` for the UI fixes) in `windows/`.
Run: `dotnet build windows/LittleHearts`, tests: `dotnet test windows/LittleHearts.Core.Tests` (set `LITTLEHEARTS_TEST_RELAY` for the relay tests).
Test switches: `LITTLEHEARTS_RELAY`, `LITTLEHEARTS_PROFILE`, `LITTLEHEARTS_OPEN=1`.

- 26 tests pass, including the shared vectors and three end-to-end tests on the local relay.
- Checked with two running copies: pairing with emoji, sending, offline delivery after restart, clear, unlink reaching the other side, tray icon left-click open and close, tray menu.
- Not checked: the online relay, the Mac app, "Quit", other taskbar positions and display scales, light theme, Windows 10.
- Not built yet: 6-character codes, support ID, "Send log" (waiting for the protocol update), and the later plan steps.
- Relay note: it expires pairings only when a message arrives, so an idle app should not rely on `pair.failed`.
