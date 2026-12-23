# Resizable panel, height that fits each view, matching bubbles

Rule from Neel: do it the way Microsoft says; custom UI code is the last resort. Read `CLAUDE.md` and `windows/LittleHearts`. Edit only `windows/`. No new packages. Never log message text or keys.

1. Resizable panel: `OverlappedPresenter.IsResizable = true` with `PreferredMinimumWidth` / `PreferredMinimumHeight` (in physical pixels for the current DPI; minimum width about the current 380 epx). Stays borderless, rounded, next to the taskbar when opened, not maximizable.
2. Height fits the view again: after navigating (and when the current view's content changes, e.g. a message arrives or the About expander opens), size the window once to the page content's desired height, capped at the work area, bottom edge anchored. One `AppWindow` move-and-resize call. No window animation, no timers, no layout-updated polling.
3. Once the user drags the window to a size, keep that size for every view and across restarts (local settings); pages then scroll or stretch inside it. Tell our own resizes apart from the user's through `AppWindow.Changed` or the size-move window messages.
4. Contents are responsive at any width and height: stretch alignment, no fixed widths; emoji grid and bubbles reflow. Reasonable `MaxWidth` for content in a very wide window.
5. Both message bubbles (partner's and yours) use the same padding, header row height and corner radius. Today the partner's header is taller because of the 40 px clear button, so the timestamp sits lower. Keep the clear button usable without making that row taller.

Build: `dotnet build windows/LittleHearts --no-restore -o "$TEMP/lh-build"` (zero warnings), then Core tests. Do not launch the app. Report in under 8 lines.
