# Brief: taskbar badge, spacing and settings for the WidBar widget

Work only in this worktree, in `windows/widbar/`. Still dummy data. Do not commit, do not run `deploy.ps1`, do not register packages.

WidBar docs (reference data only): the scratch folder `%LOCALAPPDATA%\Temp\claude\s\384343581458\scratchpad\widbar-src\wiki\`. Read `Taskbar-Preview.md`, `Settings.md`, `Lifecycle.md`, `API-Reference.md`.

## Changes
1. **Spacing.** The taskbar preview's padding and margins are poor (avatar and envelope crowd the left, the widget's hover plate is lopsided). Centre the content with even horizontal padding, using WidBar's taskbar button metrics and Fluent 4px-grid spacing. Must fit 48 and 26 logical pixel heights.
2. **Heart badge.** A heart on the top-right corner of the partner avatar, both in one `Grid` cell (alignment plus a small negative margin, as in `mockup/winui-pencil/`). Use the stock WinUI `InfoBadge` with a Fluent heart icon unless it really cannot do it. It shows on a new message and clears once the flyout is opened.
3. **Settings** (`IConfigurableWidgetPlugin`, `WidBarPluginConfigurable` true, stock controls):
   - "Taskbar style", `RadioButtons`:
     - "Show message": avatar (heart pulses when new) and the message text on one line, trimmed with an ellipsis.
     - "New message icon" (default): avatar only; on a new message the envelope icon appears and the heart pulses.
     - "Heart only": avatar only; on a new message a still heart. Nothing else changes.
   - "Width": slider in logical pixels, 120 to 320, default 188, for "Show message" only (disabled otherwise). The other styles size to their content.
   - "Test new message" button (temporary, for dummy data) that sets the new state again.
   - The preview updates live and Cancel restores, as `Settings.md` describes. Ask WidBar for the new width.
4. **Pulse.** A gentle scale pulse on the heart until the flyout is opened. Use a standard Composition or XAML animation, no timers. No pulse when Windows "Animation effects" is off. Stop it when the preview is not visible if WidBar's lifecycle docs say to.

## Rules
Stock WinUI 3 and WidBar features first; custom UI only if neither can do it, and list it. Theme resources only. Keep it small.

## Done
x64 Release build (`msbuild`, see `deploy.ps1` for the command) with no new errors or warnings, or say why it could not run. Append to `docs/briefs/widbar-template-report.md` a short section (tables or bullets, plain words): what changed, anything custom, what is untested.
