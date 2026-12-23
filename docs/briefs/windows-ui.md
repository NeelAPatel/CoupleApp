# Task: build the new Windows UI (WinUI 3)

Read first: `CLAUDE.md`, `docs/ui-spec.md` (wins over everything), `mockup/ui-v2/` (`views.js`, `app.js`, `win.css`: layout, order, wording and flow; do not reuse its code), `docs/plan.md`, then `windows/`.

Rewrite the views in `windows/LittleHearts` to match the spec's screens and the Windows control mapping. Stock WinUI 3 Fluent controls and theme resources, as little restyling as possible, light and dark. Same layout, order and wording as the prototype (the Mac app is being built to the same one). Keep files small, split by concern. Accent colour in one place; do not change the accent or app icon.

Community Toolkit `SettingsControls` and `Segmented` packages are already added and restored. No network: add no other packages; use `dotnet build --no-restore` / `dotnet test --no-restore`.

## Behaviour the app lacks
- Local partner name and avatar (stored locally, "Name your partner" screen, editable). Never sent.
- Bubble for our last sent message with time and status icon (sending ring, sent check, held/other warning, error). Persist it so it survives restart.
- No "Partner unlinked" view: go to First run.
- Partner presence shown separately from server status. The relay already sends `partnerOnline` in `ready` and `presence`, and the client has `PartnerOnline`; also treat the partner as online at `pair.done`. No relay or protocol change.
- Right-click tray menu is a WinUI `MenuFlyout` with `ContextMenuMode.SecondWindow`.
- Settings screen as in the prototype: partner name, theme (System/Light/Dark, persisted and applied), auto-clear (Never/1/8/24 h, persisted, actually clears the received message, also after restart), start at login (HKCU Run key, default on; skip writing it when `LITTLEHEARTS_PROFILE` is set, so tests never touch it), send log, support ID, unlink.
- Leave OUT of Settings: notification, hide-text, sound and full-quiet switches (notifications are not built). No notifications, heart badge, animation, installers or updates.

## Bug to fix
In dark mode the message TextBox turns white when focused. Find the cause, fix it for every TextBox.

## Rules
- Write only inside `windows/` and your report. Do not touch `macos/`, `shared/`, `server/`, `docs/plan.md`. Do not commit. Do not start long-running processes or launch the app.
- Never log message text, keys or tokens. A corrupt or old-format stored file must not crash or lose the pairing.
- Put new non-UI logic in `LittleHearts.Core` with tests. All tests must pass and the build must have no warnings.
- Do not connect tests to the online relay.

## Report
`docs/briefs/windows-ui-report.md`, under 30 lines: what was built, exact build and test results, what deviates from the spec and why, what was not verified. Claim nothing you did not run.

## Stages
Done one per run. Already in the tree: TextBox style fix, partner presence at pair.done.
1. Core only (`LittleHearts.Core` + tests): partner profile (name, avatar), settings (theme, auto-clear, start at login), persisted last sent message with status, auto-clear.
2. Paired view (`Views/PairedView`): header with avatar, name, presence, server status, settings button; partner bubble; our bubble; reply box.
3. First run, enter code (six cells), your code, confirm pair, name/avatar screen, emoji picker.
4. Settings screen, unlink dialog, tray menu, apply theme, start at login, remove the partner-unlinked view.
Implement your stage completely in code before reporting; a report with no implementation is a failure.
