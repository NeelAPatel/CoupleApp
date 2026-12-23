# Brief: make the widget settings match other WidBar widgets

Work only in this worktree, in `windows/widbar/`. Dummy data. Do not commit, deploy or register.

**Problem:** our settings are a bare radio list and slider. WidBar's own widgets (for example Shelf) show:
- A top card "Live preview" with a subtitle, the current width ("191 px wide") and a sample of the taskbar widget using the current options.
- A bold section header ("Taskbar"), then one card per setting: icon on the left, title with optional description, control on the right.
- Dropdown (ComboBox) for layout choices, slider plus NumberBox for numbers, ToggleSwitch with On/Off. Disabled cards are dimmed.
- WidBar provides the window, Save and Cancel.

**Do that.** First check what WidBar offers: `Settings.md` in `%LOCALAPPDATA%\Temp\claude\s\384343581458\scratchpad\widbar-src\wiki\`, the public types and XML docs of the `WidBar.SDK` 2.3.0 NuGet package, and the template. Use those if they exist; else CommunityToolkit `SettingsCard` (the version `windows/LittleHearts` uses). Fluent System Icons only, no Segoe glyphs. Theme resources only. No custom controls unless neither can do it; list any.

Keep the same settings: taskbar style (ComboBox: Show message, New message icon, Heart only), width (Show message only), Test new message. The live preview updates as they change.

Done: x64 Release `msbuild` (command in `deploy.ps1`; if the sandbox blocks it, say so). Append a few bullets to `docs/briefs/widbar-template-report.md`.
