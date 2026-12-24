# Windows Settings gate report

Implemented the paired-only Settings gate.

- The tray menu is built once; its Settings item now follows `client.State == ClientState.Paired` through `UpdateMenu`.
- `App.ShowSettingsWindow` returns unless paired. The app subscribes to `client.Changed`, marshals the state check to the UI thread, closes Settings when pairing ends, and unsubscribes on shutdown. A pending unlink dialog closing during unlink is handled without surfacing an `InvalidOperationException`.
- Checked the panel page flow (`PairedPage` → `NavigateToSettings`), the `PanelWindow.ShowSettings` and unlink confirmation methods, tray activation, and notification service. The panel page only exists in the paired route; all entry methods converge on the guarded app method. No notification activation path opens Settings, and there are no Settings keyboard shortcuts.

## Verification

- `dotnet test windows/LittleHearts.Core.Tests`: passed, 48 passed and 7 skipped.
- `dotnet build windows/LittleHearts -p:Platform=x64 -p:OutDir=<temp>`: succeeded to `%TEMP%\LittleHearts-pairs-settings-build\` (0 errors; NuGet vulnerability metadata was unavailable, NU1900).
- Did not launch or stop the app.
