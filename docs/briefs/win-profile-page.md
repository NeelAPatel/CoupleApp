# Windows: cleaner profile editor page (approved by Neel, 23 December 2026)

Change `windows/` only. No change to what is sent (`shared/protocol.md`). Read one file at a time, at most 150 lines per command.

Files: `Views/SettingsProfileEditor.cs`, `Views/AvatarPickerView.cs`, the other places that host `AvatarPickerView` (first-run `AvatarPickerPage`), `PanelWindow.xaml.cs`, and `LittleHearts.Core` only if needed.

## Layout, top to bottom (WinUI controls, Fluent spacing)
1. One avatar circle (about 104 px) with a pencil badge at bottom right. The whole circle is a button (accessible name "Change emoji") that opens the Windows emoji panel. Small caption under it: "Click to change emoji".
2. Remove the second preview, the visible "Choose an emoji" text box, the "Choose emoji" button and the Win + . hint. A visually hidden but focusable text box still receives the pick (opacity, not Visibility, so it can take focus). The panel should appear near the avatar.
3. "Name" header and the name field.
4. Partner page only: a bordered card titled "Use what your partner chose" with two rows, each with its current value underneath and a `ToggleSwitch`:
   - "Their name" (value: the name they sent)
   - "Their emoji" (value: the emoji they sent)
   If nothing was received for a row, show "Not sent yet" and disable that switch.
   The two switches are independent. On = that field above shows their value. Editing that field by hand turns only its switch off. Off again = restore the earlier draft of that field. This replaces the "Use their name and avatar" toggle. Changes apply only on Save; Cancel and Back discard. Client updates must not overwrite an unsaved edit.
5. Note: partner page "Only you see these changes."; own page "Your partner sees this with your next message."
6. Cancel and Save stay pinned at the bottom.

First-run emoji choosing uses the same single clickable circle.

## Also
In `PanelWindow.xaml.cs` the trial stops the panel closing on focus loss for the whole avatar page. Narrow it: skip closing only while the emoji panel is open (from pressing the circle until an emoji arrives or the window is activated again).

## Check
Saving name-only, emoji-only, both and neither override must persist correctly; add Core tests if Core changes. Build x64 and run `LittleHearts.Core.Tests`. Do not launch the app, do not commit. Reply in under 12 lines.

## Saving (already checked, no Core change needed)
`client.SetProfileAsync(new PartnerProfile(name, avatarOverride))` stores each part on its own: an empty name means "use their name", a null avatar means "use their emoji". So on Save pass `""` when the name switch is on and `null` when the emoji switch is on; `ResetPartnerProfileAsync` is only needed when both are on (or not at all). Edit the source files now; do not stop after reading. If something truly blocks you, name it in your reply.
