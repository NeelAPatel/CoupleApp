# Windows v1.0.0 release build: report (2026-12-24)

CI command (live relay): `powershell -ExecutionPolicy Bypass -File windows/build-installer.ps1`
Test installer: add `-Relay wss://littlehearts-relay-test.neobuilds.workers.dev/ws`
Output: `windows/dist/LittleHearts-Setup-<VERSION>.exe`

Checked on NeoXPS: both app builds; Core tests 67 passed, 12 relay tests skipped; Avatar tests 14 passed (run by Codex, before the relay override and publish fix).
Installed test build: starts, second launch makes no second copy, reinstall closes the running copy.
Settings (Debug build, opened by a temporary hook): shows 1.0.0; Check for updates reports a failed check and offers Open releases (no release exists yet).

Not checked: pairing or messages (test relay answered 404), install on a clean PC, uninstall, Start at login on the installed release, CI run.
