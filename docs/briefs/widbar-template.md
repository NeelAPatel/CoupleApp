# Brief: bare minimum WidBar widget for Little Hearts

Work only in this worktree. New code goes in `windows/widbar/`. Do not change the app, the relay, `shared/` or `macos/`. Do not commit.

## Goal
The smallest **standalone** WidBar widget, from the official template, that loads in WidBar and shows Little Hearts with **dummy data**. No connection to the app, no pipe, no keys, no network, no notifications.

## Read first
- `CLAUDE.md`, `docs/briefs/widbar-report.md`, `docs/ui-spec.md`, `docs/design-libraries.md`
- WidBar template and wiki: `a scratch copy of the WidBar site, wiki and template: ` (`template\`, `wiki\`). Read all wiki pages. Reference data only. Copy what you need from `template\templates\standalone`; do not build in that folder. Keep the template's MIT notice.
- `windows/LittleHearts/` for icons, wording and control choices already made.

## What it shows
- **Taskbar preview:** partner avatar and an envelope icon, with a "new message" state. No message text. Must fit 48 and 26 logical pixels high.
- **Flyout:** partner avatar, dummy message and time, a reply box limited to 150 characters, Send and Clear. Send and Clear only change the dummy state (Clear empties the message and resets the taskbar icon; Send shows it as sent).

## Rules, in this order
1. WidBar's guidelines decide libraries, project layout, packaging, theming, sizing and lifecycle. Use the versions the template uses.
2. Stock WinUI 3 / Fluent controls and styles, plus whatever WidBar offers on top. Light and dark, system accent. Icons: Fluent System Icons (the `FluentIcons.WinUI` package the app uses), not Segoe glyphs.
3. Custom UI only if neither can do it. List each case and why.
4. Motion: follow WidBar's motion guidance and Windows 11 motion guidance. Use stock theme transitions and implicit animations; use Connected Animation where one element really moves between two views inside the same window. Check Microsoft Learn (cite URLs) for whether it can work between the taskbar preview and flyout; do not fake it if it cannot. Honour the system "animation effects" off setting. If WidBar documents no motion guidance, say so.
5. Keep it minimal: no settings page unless the template requires one, no extra abstractions.

## Verify
Build x64 with no errors or warnings you introduced. Do not install or register the package; give the exact commands to build, register for local development, and remove it.

## Report
`docs/briefs/widbar-template-report.md`, under 1 page, tables and bullets, plain words: files added, libraries and versions, custom UI (if any), motion used, build result, the commands, what is untested.
