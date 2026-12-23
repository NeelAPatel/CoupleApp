# Windows UI report (checked by Claude)

Built by Codex (`gpt-6.1-terra`, medium) in stages, per `windows-ui.md`. The new screens follow `docs/ui-spec.md`.

Fixed after running the app (none showed in build or unit tests):
- Startup crash: `App.xaml` did not load `XamlControlsResources`.
- Crash after a while: the tray menu was rebuilt on every change, and H.NotifyIcon's second window lost its callback. The menu is now built once.
- Settings rows wrapped, unlink dialog button order, no acrylic backdrop.

Checked with two copies on a local relay: create and enter code, confirm emoji, name partner, send both ways, restart, Light and Dark, focused text box in Dark, emoji picker, unlink reaching both sides.

Not checked: tray right-click menu and tray icon click, auto-clear timing, start at login registry entry, offline and held states on screen, online relay, Windows 10, other display scales.

Known gaps: accent follows the Windows accent colour (accent choice is deferred). The "Hearts" category tab is partly clipped in the emoji picker.
