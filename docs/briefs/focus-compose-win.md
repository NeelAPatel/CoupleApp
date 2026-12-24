# Brief: focus the message box when the panel opens (Windows)

Request: "when I click the Windows system tray to launch Little Hearts, automatically focus and activate the text field so it's only one click to start typing."

Work only in `windows/LittleHearts`. Read `../../docs/plan.md` rules if needed. Do not commit.

## Start here
- `PanelWindow.xaml.cs`: `Toggle`, `OpenPanel` (entrance storyboard, `Activate`, `SetForegroundWindow`, `PanelOpened`), `OnActivated` + `deactivationTimer`.
- `TrayController.cs`: left click and the menu's Open (H.NotifyIcon, `ContextMenuMode.SecondWindow`).
- `Pages/PanelPages.cs` (`PanelOpened`, `FocusOnArrival`), `Pages/PairedPage.xaml.cs`, `Views/PairedView.xaml(.cs)` (message box).
- `Pages/EnterCodePage.xaml.cs` already requests input focus on arrival and on open; follow that pattern if it works well.

## Requirements
1. Opening from the tray (left click, and tray menu Open) leaves keyboard focus in the message box with a caret. Typing works with no extra click. The window must really become the foreground window: check what can stop `SetForegroundWindow` / focus here (menu flyout window closing and taking focus back, page not loaded yet, control disabled, focus called before the window is activated).
2. Cover: first open after launch, reopen after closing, open while a dismiss animation is running, returning to the paired page from another page or pane (e.g. the avatar picker, or Settings closed), and during the fade/slide entrance.
3. When the message box is not shown (unpaired / setup / confirm), do not change behaviour.
4. Do not break the entrance animation or close-on-outside-click (the deactivation timer). Do not steal focus while the panel is already open (incoming messages, `Refresh`), and don't pull focus out of a dialog or the emoji panel.
5. A notification click that opens the panel must not behave worse than before.
6. Built-in WinUI / Win32 ways only, following Microsoft's documented guidance for focus management; no hacks such as AttachThreadInput or fake input unless nothing else works, and say so if that happens.
7. The focused text box must still look right in dark mode (there was once a white-on-focus bug; check the box's styles/resources).
8. Smallest diff possible.

## Verify
Build: `dotnet build -c Release -p:Platform=x64` (or whatever the project uses). Run `dotnet test ../LittleHearts.Core.Tests` if you touch Core (you shouldn't). Don't launch the app or use screen control.

## Report
Write `../../docs/briefs/focus-compose-win-report.md`, short: cause, what changed (file:line), build result, what you could not verify.
