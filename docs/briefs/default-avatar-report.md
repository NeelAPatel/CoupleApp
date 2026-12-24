# Default avatar report

The Windows app uses the app icon when no emoji is set. Existing saved emoji are preserved; profile editors allow removal, and following a partner also follows their choice of no emoji. The protocol and shared vectors now include empty avatars. The paired view uses one display-only face control for the header and message bubbles, with no background plate.

Changes are in `shared/protocol.md`, `shared/testvectors.json`, Windows core preferences, crypto, client and notification decisions, the Windows notification service and avatar/profile/paired views, and core tests.

`dotnet test windows/LittleHearts.Core.Tests`: 48 passed, 4 skipped, 0 failed (52 total). The skipped tests require a relay. `dotnet build windows/LittleHearts`: succeeded, 0 errors, 2 warnings because NuGet vulnerability data was unavailable.

The app and its animations were not run interactively; no live relay or saved app data was used.
