# Brief: Settings gets its own window (Windows)

Neel: "move it to settings window. the content will still be similar to mac but slight differences in how its organized." The attached screenshots are inspiration (Windows 11 Settings): sidebar with a profile header, page title, group headings, `SettingsCard` / `SettingsExpander` rows. Use the winui design skill. Stock controls only, no custom animation. Keep it small.

## Build
- A normal resizable `SettingsWindow`: `TitleBar`, Mica, follows the app theme, sensible minimum size, one instance only (opening again brings it forward). Shows in the taskbar while open. Closing it does not quit the app.
- `NavigationView` with a profile header (avatar and name) and a few pages. Suggested: **Profile** (your avatar and name, unlink), **General** (start at login, show in taskbar, auto-clear), **Appearance** (theme, background), **About** (version, support ID, send log). Check `macos/` and today's `SettingsView` so nothing is lost or added. Pairing-only items stay hidden when not paired, and update live when the state changes.
- The "You" avatar picker opens inside this window (title bar back button), not in the panel. Partner name/avatar editing stays in the panel as today.
- Every existing way into Settings (panel button, tray menu, unlink confirmation, anything else) opens this window; the panel closes.

## Remove
- The Settings page from the panel, and the Settings-only pre-measuring code in `PanelWindow.xaml.cs` (`WarmSettings...`, the hidden host). The remaining panel pages keep the simple timed snap: resize before a taller page, after the transition for a shorter one.

Update the relevant lines of `docs/ui-spec.md` (and line about height animation in `docs/plan.md`). Do not copy the screenshots into the repo; it is public.

Build with `dotnet build windows/LittleHearts -p:Platform=x64 -p:RestoreIgnoreFailedSources=true -o <temp folder>` (the normal exe may be running) and run the Core tests. You cannot launch the app. Write `docs/briefs/win-settings-window-report.md`, short and plain.

## Added by Neel
"Note how they're properly sectioned out too, and there's expansion cards (3rd image), proper meaningful fluent icons only to represent the specific settings item."

- Group rows under short section headings on each page.
- Use `SettingsExpander` where a setting has details or several related rows (as in the lock screen screenshot).
- Each row gets one Fluent icon that means that setting; no generic or decorative icons, none repeated for unrelated rows.
