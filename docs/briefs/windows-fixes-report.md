Implemented the Windows fixes:

- `CoupleClient.cs` now sets online status from the live connection after a reset; `RelayTests.cs` checks that restarted, unpaired clients become online.
- `PanelPages.cs`, `ProfileView.cs`, `SettingsView.xaml`, and `EnterCodePage.xaml.cs` use the built-in back-button style above the page title. Enter code’s top button also cancels an active join.
- `EnterCodePage.xaml.cs`, `PanelPages.cs`, and `PanelWindow.xaml.cs` focus the code input on arrival, when it becomes enabled, and when the panel reopens.

The build passed with no warnings or errors. Tests passed: 41 passed, 4 skipped. The skipped tests include the updated relay integration test because no test relay was configured. The app was not launched, so the visual and focus behavior still needs Claude’s check.

Follow-up: the input did not take focus in the running app because Focus() ran before the control was loaded. It now focuses once loaded and keeps the request pending until Focus() succeeds. Checked in the app: first cell shows the caret on arrival.
