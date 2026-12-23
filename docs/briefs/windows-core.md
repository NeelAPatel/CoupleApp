# Task: Windows app core (C# / WinUI 3)

Read first: `CLAUDE.md`, `docs/plan.md`, `shared/protocol.md` (the contract; do NOT edit `shared/` or `server/`), `shared/testvectors.json`, `server/src/relay.ts` (how the relay really behaves), `mockup/` (approved look and wording; the Windows side. Do not reuse its code).

Write only inside `windows/` and your report file. Do not commit. Do not start long-running processes.

## Projects
The three `.csproj` files exist and are already restored. You have no network: add no packages; build with `dotnet build --no-restore`, test with `dotnet test --no-restore`. Add `windows/CoupleApp.slnx` if useful. Keep files small and split by concern.

- `CoupleApp.Core`: no UI, no Windows-only APIs. Encodings, crypto, text limits, frames, WebSocket connection (keepalive, 60 s dead-link, reconnect backoff), and the client state machine (unpaired, creating/joining, comparing emoji, paired, unlink pending). Storage behind an interface.
- `CoupleApp.Core.Tests`: every value in `testvectors.json` reproduced; end-to-end tests of two in-process clients against a real relay, run only when env var `COUPLEAPP_TEST_RELAY` holds its ws URL (skip visibly otherwise): pair, emoji match, send, receive, ack, offline delivery of only the latest, restart and reconnect, resend after reconnect, unlink online and offline, mismatch/cancel, bad code.
- `CoupleApp`: unpackaged WinUI 3 tray app.

## App scope
- Tray icon (generate a simple heart icon in code or as a file). Left click toggles the panel near the tray, above the taskbar, correct at any DPI and taskbar position; it closes on focus loss. Right click: Open, Unlink, Quit. Closing the panel does not quit. Single instance per profile.
- Panel: unpaired (create code / enter code), pairing code with expiry and refresh (auto-refresh on expiry), 4 emoji with "They match" / "They don't", paired view (partner avatar default, received message, timestamp, composer with 150 grapheme counter, Send, Clear), sent/waiting state, quiet connection status.
- Clear removes the shown message locally, and it stays cleared after restart.
- Unlink: two-step confirmation saying it can't be undone and you would have to pair again. Works offline as the protocol says.
- Errors and "Update needed" as the protocol's table says.
- Store with DPAPI (current user) under `%LOCALAPPDATA%\CoupleApp\<profile>`; write atomically; a corrupt file must not crash the app. Persist the received message before `ack`, and the unsent outgoing message until `sent`.
- Relay URL: env var `COUPLEAPP_RELAY`, default `ws://127.0.0.1:8787/ws`. Profile: env var `COUPLEAPP_PROFILE`, default `default` (lets two copies run on one PC).
- Never log message text, keys or tokens.
- Fluent / WinUI controls, system light/dark, short concise text.

Out of scope: notifications, presence display, heart badge, auto-clear, animation, start at login, avatar picker, settings, installers, updates.

## Report
Write `docs/briefs/windows-core-report.md`, under 30 lines: what was built, exact build/test results, what was not verified, anything in the protocol that is unclear or wrong. Do not claim anything you did not run.
