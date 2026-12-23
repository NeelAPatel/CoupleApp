# Windows settings polish report

- Updated Settings icons: Theme `PaintBrush`, Start at login `WindowArrowUp`, Show in taskbar `PanelBottom`, and Send log `Megaphone`. `WindowArrowUp` and `PanelBottom` are the closest matching installed FluentIcons glyphs. Renamed the visible Support ID label to Pairing ID and updated its copy tooltip and accessibility name.
- Both profile cards now use one inline editor with an avatar preview, name, visibility note, emoji search, category selector, Recent and Emoji grids, and a pinned Cancel/Save footer. Profile changes, including your own name and avatar, apply only on Save. Cancel and the title-bar back button discard drafts. Client updates preserve dirty fields.
- Extended the shared `AvatarPickerView` for the editor and panel. Emoji render at 28 px in 48 px cells; the two single-select grids keep one selection between them. The panel's picker and partner editor continue using the same view and existing flows.
- Build: succeeded with two NU1900 warnings because the NuGet vulnerability feed was unreachable. Core tests: 41 passed, 4 skipped, 0 failed. The app was not launched.
