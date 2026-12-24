# Brief: notification uses the new app icon (Windows)

- In `windows/LittleHearts/NotificationService.cs` point the registry `IconUri` at `windows-256.png` in `AppContext.BaseDirectory` (the csproj already copies it; no background plate).
- Delete `windows/LittleHearts/notification-icon.png` and its `<Content>` line in the csproj. Confirm nothing else references it or the old drawn heart icon.
- No other changes. Do not commit, do not launch the app.
- Check: `dotnet build windows/LittleHearts/LittleHearts.csproj -c Release` and `dotnet test windows/LittleHearts.Core.Tests`.
- Report in `docs/briefs/app-icon-toast-report.md`, under 10 lines. If the sandbox blocks a check, say so.
