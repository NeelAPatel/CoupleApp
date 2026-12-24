# UI build spec

Neel approved the prototype in `mockup/ui-v2/` for layout and flow (2026-12-22). This spec adds his last feedback and wins wherever the two differ. **Build the Mac app first.** Run the prototype with `python -m http.server 8765` in `mockup/ui-v2/`.

## Rules for both apps
- Use stock native controls with as little restyling as possible.
- Icon-only buttons are welcome (refresh, copy, edit, settings, close, send), each with a tooltip and accessibility label.
- Emoji are only for avatars and message text. Everything else is an icon or glyph, coloured when it shows state.
- In a button pair, the main (default) button is on the **right**, including dialogs.
- Accent colour and app icon: Neel prefers pastel and dislikes the current ones. Leave for later; keep the colour in one place.
- Same layout, order and wording on both.
- No Settings until two people are linked: no button, tray or menu-bar item or shortcut reaches it, and an open Settings window closes when the link ends.

## Changes from the prototype
| Screen | Change |
|---|---|
| Six-character code | Six square fields that act like one input: typing advances, Backspace deletes and steps back, arrows move, paste fills all. No clicking or tabbing between them. |
| Your code | Refresh and copy as icon buttons. |
| Compare emoji | Titled "Confirm pair". Text: "Ask your partner: do these emoji match?" "They don't match" left, "Confirm pair" right. |
| Name and avatar (Mac) | Pencil badge overlaid on the avatar's bottom-right corner; clicking the avatar edits it. |
| Name and avatar (Windows) | Round pencil button overlaid on the avatar's bottom-right corner, as on Mac (locked 2026-12-23; spike: `mockup/winui-pencil/`). Build on both apps together. |
| Emoji picker | The system emoji panel (Win + .), opened by clicking the avatar circle. No in-app grid. |
| Paired view | Header, partner's bubble, **our last sent message** bubble, reply box. Partner's time has a small clock icon. Our bubble has its time and a status icon. |
| Long message | Show 3 lines, then scroll inside the bubble. Limit stays 150, and the scroll area covers a later increase. |
| Held message | Text "Holding your message". |
| Send status | Icon beside our message: sending, sent, warning (held or other), error. No emoji. |
| Partner unlinked | No such view. Go back to First run. |

## Control mapping: Mac (SwiftUI, AppKit only where needed)
| Part | Control |
|---|---|
| Menu bar item and panel | AppKit `NSStatusItem` + `NSPopover` with `NSHostingController` (keeps the text item and right-click menu) |
| Right-click menu | `NSMenu` |
| Panel navigation | `NavigationStack`, or a simple view switch if the popover resizes badly |
| Avatar with pencil | `Button` with `.overlay(alignment: .bottomTrailing)`, symbol `pencil.circle.fill` |
| Status dot | `Image(systemName: "circle.fill")`, coloured |
| Bubbles | `Text` in `ScrollView`, capped at 3 lines, system material |
| Time / clear | `Label` with `clock`; `Button` with `xmark` |
| Reply box | `TextField(axis: .vertical)`; Return sends, Shift+Return adds a line |
| Send | `.buttonStyle(.glassProminent)`, symbol `arrow.up` |
| Send status | `ProgressView` (sending), `checkmark` (sent), `exclamationmark.triangle` (held), `exclamationmark.circle` (error) |
| Code entry | One hidden `TextField` drawn as six square cells |
| Code screen icons | `arrow.clockwise`, `doc.on.doc` |
| Buttons | `.glass` and `.glassProminent`; `.keyboardShortcut(.defaultAction)` on the main one |
| Settings | `Form` with `.formStyle(.grouped)`: `Toggle`, `Picker` (`.segmented` for theme, `.menu` for auto-clear) |
| Emoji picker | The system emoji panel (Win + .), opened by clicking the avatar circle. No in-app grid. |
| Unlink confirm | `.alert`; check it behaves inside a popover, otherwise an in-panel overlay |
| Server / update notices | Inline `Label` with a warning symbol |
| Notifications, login item | `UNUserNotificationCenter`, `SMAppService` |

Requires macOS 26.

## Control mapping: Windows (WinUI 3)
| Part | Control |
|---|---|
| Tray icon and flyout | Existing `TaskbarIcon` and panel window, with `DesktopAcrylicBackdrop` and rounded corners |
| Right-click menu | WinUI `MenuFlyout` (`ContextMenuMode.SecondWindow`, not the native popup) |
| Avatar with pencil | Settings header and first-run About you: emoji in a circle; round `Button` with Segoe Fluent `Edit` (E70F) in the same `Grid` cell, bottom-right, solid theme fill. Paired panel avatars and editor-page previews are plain, non-clickable circles. |
| Bubbles | Card `Border` holding `ScrollViewer` + `TextBlock` |
| Time / clear | `FontIcon` clock (E917); subtle button (E711) |
| Reply and send | `TextBox`; `AccentButtonStyle` with Send (E724) |
| Send status | `ProgressRing`, CheckMark (E73E), Warning (E7BA), Error (E783) |
| Code entry | One `TextBox` behaviour drawn as six square cells |
| Code screen icons | Refresh (E72C), Copy (E8C8) |
| Settings | One centred, scrolling `SettingsWindow` page (about 560×760, max content width 640) with a `TitleBar`, Mica/Acrylic backdrop, and no navigation or tabs. The header has circular `AvatarEditor` controls for both profiles with a regular outline heart (EB51) and arrows between them; an unpaired client sees only their own profile. Group `SettingsCard` rows under Messages, Appearance, Startup, and Partner headings. Use `ComboBox` for auto-clear, theme, and material; `ToggleSwitch` with On/Off text for login and taskbar settings. About uses one `SettingsExpander` with the version beside Little Hearts and Pairing ID/copy and Send log rows inside. Both profile cards open the same editor inside Settings: plain large avatar preview, name, visibility note, “Avatar emoji” header, search, `SelectorBar`, Recent, and one virtualized `GridView` for all emoji. Keep the name/search/category controls fixed while the grid scrolls; keep Cancel and Save pinned at the bottom. Changes to either profile apply only on Save, while Cancel and the title-bar back button discard. Partner editing uses a staged `ToggleButton` with a checkmark to use the partner's own name and avatar; manual edits turn it off. Keep one selected emoji and do not let client updates replace dirty name/avatar drafts. Show save failures with `InfoBar`. |
| Theme / emoji categories | Community Toolkit `Segmented` |
| Emoji picker | The system emoji panel (Win + .), opened by clicking the avatar circle. No in-app grid. |
| Unlink confirm | `ContentDialog` with our buttons ordered main-right; check it fits the small window |
| Notices | `InfoBar` |
| Notifications | App notifications (`AppNotificationBuilder`) |

All Windows icons are `FontIcon` glyphs using `SymbolThemeFontFamily`; the rendered, checked codepoint sheet is `docs/briefs/glyphs.png`. The font has a color palette (E790) but no standalone paintbrush, so Theme uses the appearance palette. Unlink uses the Link (E71B) and Cancel (E711) glyphs together because the font has no standalone unlink glyph.

Build the Windows app to validate the current WinUI APIs and XAML.
