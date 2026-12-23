# Brief: redesign the Windows Settings window (Neel approved this layout)

Change `windows/LittleHearts`. Use the winui design skill. Stock and existing controls only, no custom animation. Keep it small.

## Layout
One centred, scrolling page (max width about 640), no `NavigationView`, no tabs. Default window about 560x760, resizable with a sensible minimum. Delete the four separate settings pages.

```
        (avatar+pencil)   <──  ♡  ──>   (avatar+pencil)
            Neel                            Partner name
            You                             Your partner
 Messages
   [card] Auto-clear          "Remove messages after a while"     [ComboBox]
 Appearance
   [card] Theme               "Light, dark or match Windows"      [ComboBox: Use system / Light / Dark]
   [card] Background          "Window material"                   [ComboBox: Mica / Acrylic]
 Startup
   [card] Start at login      "Open when you sign in to Windows"  On/Off + ToggleSwitch
   [card] Show in taskbar     "Keep an icon on the taskbar"       On/Off + ToggleSwitch
 Partner
   [card] Unlink              "Clear messages and pair again"     [Unlink]
 About
   [SettingsExpander] Little Hearts, version on the right; inside: Support ID (copy), Send log
```

- Header: two circular avatars with the edit pencil (reuse `AvatarEditor`, the pencil overlay design is already settled). Between them arrows and an **outline** heart (Fluent icon, regular; not filled, not an emoji). Names under each.
- `SettingsCard` / `SettingsExpander` rows, one meaningful Fluent icon each, short section headings. Toggles show On/Off text.
- Save errors use an `InfoBar`, not red text.
- Not paired: only your circle (no heart, no partner), no Partner section.
- Everything updates live when client state, names or avatars change.

## Editing
Clicking either circle opens an editor inside the same window (title bar back button) with the name box and emoji picker. Partner side also has the existing **"Use their name and avatar"** button and behaves like today's `ProfileView` (local override only). Reuse the existing views and picker; saving behaves as it does today for each. The panel's partner editing stays unchanged. Unsaved text must not be overwritten by a live update.

Keep existing behaviour otherwise (every entry point, single instance, unlink confirmation). Update the settings lines in `docs/ui-spec.md`.

Build with `dotnet build windows/LittleHearts -p:Platform=x64 -p:RestoreIgnoreFailedSources=true -o <temp folder>` (the normal exe may be running) and run the Core tests. You cannot launch the app, and the `winapp` CLI is not needed. Write `docs/briefs/win-settings-redesign-report.md`, short and plain. Implement all of it; a report without code is a failure.
