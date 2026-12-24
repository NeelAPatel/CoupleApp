# Brief: use the new app icon (Windows and Mac)

Art is in `shared/icon/` (do not edit or regenerate it). No new drawing code where the platform can load the file.

## Windows (`windows/LittleHearts`)
`shared/icon/windows.ico` has no background plate. Use it, never a plated version, for:
- `<ApplicationIcon>` (exe, taskbar, Explorer).
- Panel and Settings windows: `AppWindow.SetIcon`; Settings `TitleBar` also shows it (`IconSource`).
- System tray (`TrayController`): replace the hand-drawn GDI heart (`CreateHeartIcon`, delete it and unused usings/interop) with the .ico, loading the frame that matches the current small-icon size for the DPI.
Ship the .ico (and `windows-256.png`, for the notification branch) to the output folder via the csproj, linked from `shared/icon`, no copies in the repo. Load from `AppContext.BaseDirectory`.
Notifications code is on another branch; do not add any.

## Mac
`macos/Scripts/make-icon.swift` draws a pink heart symbol. Make it draw `shared/icon/mac-default.svg` (NSImage loads SVG natively) into each size instead: no background fill (the SVG has its own plate and transparent margin). Pass the SVG path as an argument from `macos/build-app.sh`. Fail loudly if it can't be loaded. Do not change the menu bar item. You cannot build Swift here; say so.

## Check
`dotnet build windows/LittleHearts/LittleHearts.csproj -c Release` and `dotnet test windows/LittleHearts.Core.Tests`. Do not launch the app, do not commit.

## Report
Write `docs/briefs/app-icon-report.md`, under 20 lines: files changed, build/test result, anything not done.
