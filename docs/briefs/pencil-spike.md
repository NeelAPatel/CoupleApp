# Brief: WinUI 3 spike, pencil overlaid on an avatar

Throwaway app in `mockup/winui-pencil/` only. Do not touch anything else (except the report). Do not commit.

## Goal
Show that the macOS look (small round edit button overlapping the avatar's bottom-right corner) works in WinUI 3.

## App
- Unpackaged, self-contained WinUI 3 app; copy package versions, target framework and relevant properties from `windows/LittleHearts/LittleHearts.csproj`. No other packages. Project name `PencilSpike`.
- One small window (about 460x420), Mica or Acrylic backdrop, follows system theme.
- Two columns side by side, names below: "Sam" with 🐻 and "You" with 🦊. Avatar: 80px circle, emoji centred.
- Pencil: a single-cell Grid sized to the avatar; a 28px round `Button` with `FontIcon` E70F, `HorizontalAlignment=Right`, `VerticalAlignment=Bottom`, overlapping the edge slightly (negative margin if it is not clipped). Opaque theme-resource background so the emoji does not show through, also on hover and pressed. Tooltip and `AutomationProperties.Name`.
- Under each, also show a second variant for comparison: `PersonPicture` with the same overlaid button.
- Clicking a pencil opens a `Flyout` with a few emoji; choosing one updates that avatar.
- Use theme resources for colours, no hard-coded ones.

## Check
Try `dotnet build -c Debug` in the folder. If restore fails in the sandbox, say so and stop; do not work around it. Do not launch the app.

## Report
`docs/briefs/pencil-spike-report.md`, under 10 lines.
