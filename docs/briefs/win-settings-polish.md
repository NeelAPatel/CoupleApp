# Brief: settings icons and one shared profile editor (Windows)

Change `windows/LittleHearts` only (plus `docs/ui-spec.md`). Stock controls.

## Settings page
- Theme icon: paintbrush.
- Start at login icon: the Windows Settings "Startup apps" icon (attached image: rounded window with a small circled up-arrow at its bottom right).
- Show in taskbar icon: the Windows "Taskbar settings" icon (attached image: rectangle with a bar along the bottom).
- Megaphone icon for Send log.
- "Support ID" is now "Pairing ID" everywhere the user sees it (labels, tooltips, accessibility names).
Pick the closest `FluentIcons` enum name (check the names in the installed package), or a `FontIcon` with the Segoe Fluent Icons glyph if that is the exact match. List your choices in the report.

## Editing you / your partner: one shared editor, inside the Settings window
Same layout for both; only wording differs. Everything is on this one page, no second picker page:
- large avatar preview, name box, a short note ("Your partner sees this with your next message." / "Only you see this.")
- emoji search box, category `SelectorBar`, Recent and Emoji grids, inline
- partner only: the "Use their name and avatar" button
- Cancel and Save, always visible at the bottom (not scrolled away). Nothing is saved until Save, **for your own profile too** (name and avatar). Cancel and the title bar back button discard.
- Emoji noticeably bigger than now (about 28 px glyphs in 48 px cells), and the chosen one shows a selected state: use `GridView`'s own single selection, and keep only one selected across the Recent and Emoji grids.
- A live update from the client must not overwrite unsaved name or avatar changes.
Reuse/extend `AvatarPickerView` rather than copying it. The panel's own avatar picker and partner editing keep working as they do now (they may get the bigger, selectable emoji).

Build with `dotnet build windows/LittleHearts -p:Platform=x64 -p:RestoreIgnoreFailedSources=true -o <temp folder>` and run the Core tests. You cannot launch the app. Write `docs/briefs/win-settings-polish-report.md`, short. Implement all of it.
