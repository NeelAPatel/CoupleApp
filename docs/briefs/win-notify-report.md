# Windows notifications report

Status: implemented. Windows runtime behavior has not been manually verified.

Files changed:
- windows/LittleHearts.Core/Preferences.cs: persisted notification defaults.
- windows/LittleHearts.Core/NotificationDecision.cs: notification privacy and suppression decisions.
- windows/LittleHearts.Core.Tests/NotificationDecisionTests.cs: decision tests.
- windows/LittleHearts/NotificationService.cs: per-profile registration, guarded toast lifecycle and activation, message tracking, privacy, and Win2D emoji PNG rendering.
- windows/LittleHearts/App.xaml.cs: service startup, settings integration, and shutdown.
- windows/LittleHearts/PanelWindow.xaml.cs: panel visibility and opening notification cleanup.
- windows/LittleHearts/SettingsWindow.xaml and SettingsWindow.xaml.cs: Notifications controls, Windows settings link, and local test.
- windows/LittleHearts/LittleHearts.csproj: Win2D and notification icon output.
- windows/LittleHearts/notification-icon.png: placeholder pink heart icon, based on the Mac icon's colors and composition.
- win-notify-report.md: this report.

Verification:
- `dotnet build windows/LittleHearts`: passed, 0 warnings and 0 errors.
- `dotnet test windows/LittleHearts.Core.Tests --filter FullyQualifiedName~Notification --no-restore`: passed, 2 tests, 0 failed, 0 skipped.
- Full test suite was not run in this stage, as requested; its result and count are unverified.
- Toast display, Windows notification settings status, click activation, cleanup, persistence across launches, profile isolation, and color emoji rendering were not verified in a running Windows app. The placeholder icon is an approximation of the Mac system heart symbol.
