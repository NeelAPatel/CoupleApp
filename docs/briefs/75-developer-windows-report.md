# 75 · Developer identity (Windows) report

Every non-release Windows build now defaults to Developer identity and the test relay. Only the release workflow on `main` sets `LITTLEHEARTS_PUBLIC_IDENTITY=1`; trial builds use Developer identity. Cleanup scopes notification and login registry entries to the selected identity.

| Identifier | Public | Developer |
| --- | --- | --- |
| App/display name | `Little Hearts` | `Little Hearts Developer` |
| Installer AppId | `{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}` | `{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}` |
| Install folder | `LittleHearts` | `LittleHeartsDeveloper` |
| Executable | `LittleHearts.exe` | `LittleHeartsDeveloper.exe` |
| Data root | `LittleHearts` | `LittleHeartsDeveloper` |
| Mutex prefix | `LittleHearts` | `LittleHeartsDeveloper` |
| Quit event prefix | `LittleHearts-quit` | `LittleHeartsDeveloper-quit` |
| Activation event prefix | `LittleHearts-activate` | `LittleHeartsDeveloper-activate` |
| Login entry | `LittleHearts` | `LittleHeartsDeveloper` |
| Notification ID base | `LittleHearts` | `LittleHeartsDeveloper` |
| Uninstall entry | `{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}_is1` | `{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}_is1` |
| WidBar package | `LittleHearts.WidBarWidget` | `LittleHeartsDeveloper.WidBarWidget` |
| WidBar publisher | `CN=Developer` / `Developer` | `CN=Little Hearts Developer` / `Little Hearts Developer` |
| WidBar extension / ID | `com.widbar.widget` / `widget` | `com.widbar.developer.widget` / `widget-developer` |
| WidBar process | `WidBarWidget1.ExtensionApp` | `LittleHeartsDeveloper.WidBar` |
| WidBar plugin | `com.littlehearts.widget` | `com.littlehearts.developer.widget` |
| Relay | `wss://littlehearts-relay.neobuilds.workers.dev/ws` | `wss://littlehearts-relay-test.neobuilds.workers.dev/ws` |

Files changed: `.github/workflows/release.yml`, `.github/workflows/test.yml`, `docs/plan.md`, `docs/briefs/75-developer-windows-report.md`, `run-test.ps1`, `windows/Directory.Build.props`, `windows/LittleHearts.Core/BuildIdentity.cs`, `windows/LittleHearts.Core/UninstallCleanup.cs`, `windows/LittleHearts.Core.Tests/BuildIdentityTests.cs`, `windows/LittleHearts.Core.Tests/UninstallCleanupTests.cs`, `windows/LittleHearts/App.xaml.cs`, `windows/LittleHearts/LittleHearts.csproj`, `windows/LittleHearts/LoginRegistration.cs`, `windows/LittleHearts/NotificationService.cs`, `windows/LittleHearts/PanelWindow.xaml.cs`, `windows/LittleHearts/TrayController.cs`, `windows/LittleHearts/Views/UnpairedView.xaml`, `windows/LittleHearts/Views/UnpairedView.xaml.cs`, `windows/build-installer.ps1`, `windows/installer/LittleHearts.iss`, `windows/widbar/deploy.ps1`, `windows/widbar/WidBarWidget1.ExtensionApp/MainPlugin.cs`, `windows/widbar/WidBarWidget1.ExtensionApp/WidBarWidget1.ExtensionApp.csproj`, `windows/widbar/WidBarWidget1 (Package)/Package.appxmanifest`, `windows/widbar/WidBarWidget1 (Package)/Package.Public.appxmanifest`, and `windows/widbar/WidBarWidget1 (Package)/WidBarWidget1 (Package).wapproj`.

Checks:

- Core tests, Developer and public compile switches: 116 passed, 0 failed, 20 skipped each (relay and cross-platform tests; no test relay configured).
- Avatar tests: 15 passed, 0 failed, 0 skipped.
- Default and public switch Windows app builds: both passed, 0 warnings and 0 errors; their executable names are `LittleHeartsDeveloper.exe` and `LittleHearts.exe`. Public app build outputs were removed after compile checking.
- Default Developer installer compiled successfully as `LittleHeartsDeveloper-Setup-1.0.3.exe`; it was not run.
- `.github/scripts/format.sh windows`: passed.
- XML and PowerShell syntax checks passed. MSBuild resolved the app name to `LittleHeartsDeveloper` by default and `LittleHearts` with the public opt-in.
- NuGet could not load vulnerability data (`NU1900`); package restore and tests completed.

The local relay dependencies were absent, so relay and cross-platform integration tests stayed skipped. No installer or app was run, and no live relay was contacted.
