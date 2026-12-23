# Rebuild the Windows UI the platform way

Rule from Neel: do it the way Microsoft says. Custom UI code, especially animation, is the absolute last resort. If WinUI has no built-in way for something, leave it out and name it in your report. Do not invent one.

Read `CLAUDE.md`, `docs/ui-spec.md` and `windows/LittleHearts`. Keep all current behaviour, wording and screens; only structure, motion and the settings layout change. Edit only `windows/`. No new packages. Never log message text, keys or tokens.

Build: `dotnet build windows/LittleHearts --no-restore -o "$TEMP/lh-build"` (zero warnings), then the Core tests. Do not launch the app. A report without the code is a failure.

## Stage 1: navigation and window
- A `Frame` with one `Page` per screen. Navigate with `SlideNavigationTransitionInfo` (FromRight) or `DrillInNavigationTransitionInfo` going deeper, `GoBack()` going back, so the built-in transitions reverse. State changes (unpaired, pairing, paired, unlinked) clear the back stack.
- The panel has one fixed height (about 600 epx, capped at the work area). Longer pages scroll inside the page. Remove all window-resize animation, manual measuring, `TransitionView`, and the custom view transitions.
- Delete `Motion.cs`'s hover/press scaling, `LayoutUpdated` scanning, timers and cross-fades. Stock control visual states handle hover and press.
- Set `SystemBackdrop` only when the setting changes, not on every refresh.
- Panel open/close: no storyboard on the content. Use a built-in theme transition on the root if one fits, otherwise show and hide plainly.
- Keep: foreground activation, tray toggle guard, taskbar setting, Esc, borderless rounded window, correct sizing with a border and no title bar.

## Stage 2: settings page, like Windows 11 Settings
- Community Toolkit `SettingsCard` / `SettingsExpander`, grouped under `BodyStrongTextBlockStyle` section headers (margin 1,30,0,6 ; less above the first), card spacing 4, `HeaderIcon` (Fluent icon) on each, short `Description` only where it helps.
- Cards that open another page are clickable (`IsClickEnabled`, chevron), not a card holding a button.
- Controls stay on the right of the row at the panel width: override `SettingsCardWrapThreshold` and `SettingsCardWrapNoIconThreshold` in each card's (or the page's) `Resources`, below the panel width.
- Groups: Profile (your avatar, partner name), Appearance (theme as ComboBox, background), General (auto-clear, start at login, show in taskbar), then an "About" SettingsExpander at the bottom (version, support ID with copy, send log). Unlink sits in its own last group.
- Settings apply immediately.

## Stage 3: built-in motion
- `ConnectedAnimationService`: your avatar -> avatar picker and the picked emoji back to the avatar (`PrepareToAnimate`/`TryStart`, `DirectConnectedAnimationConfiguration` when going back, suppress the page transition for that navigation); typed text -> your sent bubble (default Gravity).
- Message rows appear, leave and reflow through theme transitions (`AddDeleteThemeTransition`, `RepositionThemeTransition`, `EntranceThemeTransition`) or implicit animations, not storyboards.
- After this stage `Motion.cs` should be gone or nearly empty. All motion must respect the Windows "Animation effects" setting.
