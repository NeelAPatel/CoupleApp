# Windows v1.0.0 release build

Edit only `windows/`, plus `VERSION` at the repo root. Don't commit, don't touch git, don't run or install the app, don't download anything. Keep it small; stock WinUI 3 controls; all in-app text short and plain.

1. **Version**: `VERSION` at repo root contains `1.0.0`. Builds read it (assembly and file version) and the installer script uses it. Settings > About > Version shows `1.0.0`.
2. **Release switch**: msbuild property `LittleHeartsRelease` (also picked up from an env var of the same name, value `true`).
   - Release builds: default relay `wss://littlehearts-relay.neobuilds.workers.dev/ws`, and register Start at login.
   - All other builds: default relay `wss://littlehearts-relay-test.neobuilds.workers.dev/ws`, and never write or delete the Run registry value.
   - The `LITTLEHEARTS_RELAY` env override (and other env overrides) still wins.
3. **Single copy, release builds only**: a second launch of the same profile signals the running copy to open its window, then exits silently. No `default-2` slots. Dev builds keep today's behaviour.
4. **Self-contained publish**: x64, .NET runtime and Windows App SDK runtime both included. It must run on a clean PC.
5. **Installer**: `windows/installer/LittleHearts.iss` (Inno Setup 6), per-user (`PrivilegesRequired=lowest`, `{localappdata}\Programs\LittleHearts`), Start menu shortcut, x64. Installing over an old copy closes the running app and replaces the files. It must never touch `%LOCALAPPDATA%\LittleHearts` (pairing and user data), on install or uninstall. Uninstall closes the app and removes the `LittleHearts` Run value.
6. **Build script**: `windows/build-installer.ps1`, no parameters needed, works in Windows PowerShell 5.1 and pwsh on a GitHub Actions Windows runner. Publishes with `LittleHeartsRelease=true` into a clean folder, finds `ISCC.exe` (PATH, Program Files (x86), Program Files, `%LOCALAPPDATA%\Programs\Inno Setup 6`), installs Inno Setup with winget or choco only if missing, and writes `windows/dist/LittleHearts-Setup-<version>.exe`. Fails with a non-zero exit code on any error. `windows/dist/` must be git-ignored.
7. **Check for updates** button in Settings > About: GET `https://api.github.com/repos/NeelAPatel/LittleHearts/releases/latest` (send a generic `User-Agent: LittleHearts`; short timeout). Tags are `vX.Y.Z`. If newer, or the check fails, show a button that opens `https://github.com/NeelAPatel/LittleHearts/releases/latest` in the browser. Otherwise say it is up to date. No in-app download. Put the version comparison in `LittleHearts.Core` with tests.

Check: `dotnet test` for both test projects, `dotnet build` of the app with and without `-p:LittleHeartsRelease=true`. Report what you changed, what passed and what you could not run.
