# Windows: three fixes

Work only in this worktree, in `windows/`. Use built-in WinUI controls and styles first; no custom templates or drawing. Keep the diff small. Do not commit. Do not launch the app (Claude checks it).

## 1. False "Server offline" (cause known)
The app starts with a saved token, sends `hello`, and the relay answers `unlinked` (the partner unlinked while this app was closed). `CoupleClient.Reset()` clears the data but leaves `Online` false, so the banner stays and Create code is disabled. Make `Online` reflect the live connection after a reset (`connection.IsConnected`).

In `RelayTests.OfflineUnlinkAndResendAfterRestart`, assert that the restarted clients that end up `Unpaired` become `Online`.

## 2. Back button
Every page with a back button must show it the same way, like Windows 11 Settings: top left of the page content, on its own row above the title (not centred, not beside it), no outline or fill at rest. Prefer the built-in `NavigationBackButtonNormalStyle`; one shared helper or XAML style for all of them. Cover Enter code, Settings, avatar picker, the profile/name view, and any other page with a back arrow. Keep each button's current click behaviour, tooltip and accessible name.

On Enter code, remove the extra bottom "Back" button. While joining, the top-left back button must do what that button did (cancel the join).

## 3. Enter code: focus the first cell
On arriving at Enter code, focus the code input so the first cell shows its caret and typing works at once. `PanelPage.OnNavigatedTo` currently focuses the page itself; let this page override that. Also cover: the input being disabled when the page arrives and enabled later, and the panel being closed and reopened on this page. Other pages keep today's focus behaviour.

## Check
`dotnet build windows/LittleHearts/LittleHearts.csproj` and `dotnet test windows/LittleHearts.Core.Tests` (if the sandbox blocks restore, say so).

## Report
Short: files changed, what each fix does, build/test result, anything unsure.
