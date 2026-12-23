# Brief: compare the Mac and Windows apps (read only)

Goal: the two apps should have the same layout, order, wording and behaviour, each looking native.

Read `docs/ui-spec.md`, then all UI code in `macos/Sources/CoupleApp` and `windows/LittleHearts` (XAML and code-behind), plus the core client code where behaviour comes from it. Do not change any app code. Do not build or run anything.

Skip the avatar/nickname choosing flow and the Settings "Partner" layout (still being planned in `docs/avatar-plan.md`), and accent colour and app icon (deferred).

Compare screen by screen: menu bar/tray icon and right-click menu, panel behaviour (open, close, Esc, outside click, resize, return to main), first run, your code, enter code, confirm pair, naming, paired view, composer, send status, held message, clearing, emoji picker, settings, unlink, notices, notifications, motion.

Write `docs/briefs/polish-compare-report.md`, under 120 lines, tables only:
1. Differences the user can see or feel: ID, screen, Mac (with file:line), Windows (with file:line), what the spec says, suggested side to change (Mac / Windows / both), native way to do it (the stock control or API), size S/M/L.
2. Places where an app departs from the spec, or has a UI bug visible in code.
3. What could not be judged from code and needs a look at the running app.

Order each table by how much the user would notice. Quote UI strings exactly. Only report what you checked in the code.
