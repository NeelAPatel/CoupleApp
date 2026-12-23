# Windows: animate the tray panel when it opens

Edit only `windows/LittleHearts/PanelWindow.xaml.cs`. Do not commit.

The panel already fades and slides toward the taskbar when dismissed (`ClosePanel`). Make opening the mirror image (`OpenPanel`).

- `WindowRoot` goes from opacity 0 and a 16px offset toward the taskbar (-16 when the taskbar is on top, else +16) to opacity 1 and offset 0.
- Use a Storyboard like `ClosePanel`, with Fluent's entrance easing (decelerate, KeySpline 0,0 0,1) and 167 ms.
- Set the hidden start state before `Activate()`, so no full frame flashes first.
- No animation when `AnimationsEnabled` is false.
- No animation when the panel is already visible and not dismissing (for example tray menu "Open" while it is open).
- Toggling or opening while either animation is running must leave the panel fully opaque, at offset 0, and in the right state. A stale `Completed` handler must not hide or change it.
- Do not change the dismiss animation, sizing, or positioning.

Build with `dotnet build windows/LittleHearts -o` a temporary folder inside the worktree's `bin`, and report the result and the diff summary in under 10 lines in `docs/briefs/win-entrance-report.md`. Do not launch the app.
