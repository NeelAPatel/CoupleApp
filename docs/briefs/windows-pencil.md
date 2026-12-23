# Pencil on your avatar (Windows)

Locked design: a round pencil button overlaid on the avatar's bottom-right corner. Reference: `mockup/winui-pencil/MainWindow.xaml(.cs)` (shape and placement only). Edit only `windows/`. No new packages.

- One small reusable UserControl: 80 px circle with your emoji, and a 28 px round button bottom-right (margin 0,0,-4,-4) holding FluentIcons `Edit` (never a Segoe FontIcon). Opaque theme-resource fill in rest, hover and pressed. Tooltip and automation name "Change your avatar". Clicking the circle or the pencil opens the existing avatar picker page.
- Settings: under "Profile", replace the "Your avatar" SettingsCard with this control, centred. The partner name card stays.
- Name-partner setup page: replace the "Your avatar ... Change" row with the same control, centred.
- Keep the existing Connected Animation to and from the picker working with the new control's emoji as the element.
- Leave the paired view's avatars, partner avatar, nicknames and override rules unchanged.

Build: `dotnet build windows/LittleHearts --no-restore -o "$TEMP/lh-build"` (zero warnings), then Core tests. Do not launch the app. Report in under 6 lines.
