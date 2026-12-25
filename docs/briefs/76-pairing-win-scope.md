# Brief 76.1: scope 1.0.5 pairing fixes (Windows app and relay server)

Scope only. Change no code. Write `docs/briefs/76-pairing-win-scope-report.md`, short (under 120 lines), plain words.

Read `AGENTS.md`, `docs/plan.md`, `docs/conventions.md`, the message format document, `windows/` (app, Core, installer, tests), `server/src`, `server/test`, and the 1.0.3/1.0.4 keep-pairing and install-over briefs and reports in `docs/briefs/`.

## The fixes
1. Damaged saved data must not lose the pairing, including uninstall with "Keep pairing". (Windows)
2. If one side drops while pairing, reset the other side too. Today it only happens when the dropped app is reopened. (Server and Windows)
3. An old key backup must not restore an old pairing after a downgrade: 1.0.3 installers can still replace 1.0.4. (Windows)
4. Unfinished pairings count toward the 100-couple server limit. (Server)
5. After reinstalling with "Keep pairing", the app must start with Windows again without being opened once. (Windows)

## For each fix give
- Cause, with `file:line`.
- Smallest fix. Use Microsoft's or Cloudflare's documented approach before custom code; name it (for example `File.Replace` for atomic writes, Inno Setup `[Registry]`/`[Code]`, Durable Object alarms). Say what you could not confirm from docs.
- Tests that prove it (unit or relay tests first).
- Whether the message format changes. If it does, write the exact change, and what old 1.0.3/1.0.4 apps do against the new server, and new apps against the old server.
- What the Mac half must do the same way (items 1, 2, 3): behaviour only.

Design 1 and 3 together: one saved-data story, including what the 1.0.3 code does with whatever the new code leaves on disk.

## Limits
Keep the scope small. Never touch, stop, run, or read the data of the installed public "Little Hearts" app (nothing under its AppData or registry keys). Never deploy a relay. No git commits.
