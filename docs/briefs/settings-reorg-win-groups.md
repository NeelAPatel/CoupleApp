# Windows: headed groups in Settings

Neel tested the build: the single "Messages" header looks like it covers every card below it.

Change in `windows/LittleHearts/SettingsWindow.xaml` (and `.cs` only if something depends on it):

1. Three headed groups: **Messages** (Auto-clear, Notifications), **Personalization** (Appearance, Animations), **App** (System, About). The avatar header and Us expander stay on top with no heading.
2. Spacing between groups as in Windows 11 Settings (the Sound page's "Output" / "Input"): all three headings use one shared style, BodyStrong with `Margin="1,26,0,2"`, on top of the panel's 4 px spacing. So the gap after the Us expander is the same group gap.
3. Rename the **General** expander to **System**.
4. Do not change any icon, size or variant. Keep everything else as is.

Also update `docs/briefs/settings-reorg.md`: the shared layout table (groups above; "General" is now **System** on both apps, including the Mac tab) and the Windows bullets that say there are no other headings. The page may now need to scroll when collapsed; that is acceptable, so reword the no-scroll bullet. Don't change the window size.

Build `windows/LittleHearts/LittleHearts.csproj` (Debug) and run `windows/LittleHearts.Core.Tests`. Don't launch the app, don't commit, don't touch other worktrees or processes. Reply with a short report: files changed, build and test results, anything that differs.
