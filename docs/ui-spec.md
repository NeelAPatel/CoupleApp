# UI build spec

Neel approved the prototype in `mockup/ui-v2/` for layout and flow (2026-12-22). This spec adds his last feedback and wins wherever the two differ. **Build the Mac app first.** Run the prototype with `python -m http.server 8765` in `mockup/ui-v2/`.

## Rules for both apps
- Use stock native controls with as little restyling as possible.
- Icon-only buttons are welcome (refresh, copy, edit, settings, close, send), each with a tooltip and accessibility label.
- Emoji are only for avatars and message text. Everything else is an icon or glyph, coloured when it shows state.
- In a button pair, the main (default) button is on the **right**, including dialogs.
- Accent colour and app icon: Neel prefers pastel and dislikes the current ones. Leave for later; keep the colour in one place.
- Same layout, order and wording on both.

## Changes from the prototype
| Screen | Change |
|---|---|
| Six-character code | Six square fields that act like one input: typing advances, Backspace deletes and steps back, arrows move, paste fills all. No clicking or tabbing between them. |
| Your code | Refresh and copy as icon buttons. |
| Compare emoji | Titled "Confirm pair". Text: "Ask your partner: do these emoji match?" "They don't match" left, "Confirm pair" right. |
| Name and avatar (Mac) | Pencil badge overlaid on the avatar's bottom-right corner; clicking the avatar edits it. |
| Name and avatar (Windows) | Round pencil button overlaid on the avatar's bottom-right corner, as on Mac (locked 2026-12-23; spike: `mockup/winui-pencil/`). Build on both apps together. |
| Emoji picker | Plain native grid, no outlined buttons. Categories as segmented tabs, or left/right paging. |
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
| Emoji picker | `LazyVGrid` with `.plain` buttons, segmented `Picker` for categories |
| Unlink confirm | `.alert`; check it behaves inside a popover, otherwise an in-panel overlay |
| Server / update notices | Inline `Label` with a warning symbol |
| Notifications, login item | `UNUserNotificationCenter`, `SMAppService` |

Requires macOS 26.

## Control mapping: Windows (WinUI 3)
| Part | Control |
|---|---|
| Tray icon and flyout | Existing `TaskbarIcon` and panel window, with `DesktopAcrylicBackdrop` and rounded corners |
| Right-click menu | WinUI `MenuFlyout` (`ContextMenuMode.SecondWindow`, not the native popup) |
| Avatar with pencil | Emoji in a circle; round `Button` with the FluentIcons `Edit` icon in the same `Grid` cell, bottom-right, solid theme fill |
| Bubbles | Card `Border` holding `ScrollViewer` + `TextBlock` |
| Time / clear | `FontIcon` clock (E823); subtle button (E711) |
| Reply and send | `TextBox`; `AccentButtonStyle` with Send (E724) |
| Send status | `ProgressRing`, CheckMark (E73E), Warning (E7BA), Error (E783) |
| Code entry | One `TextBox` behaviour drawn as six square cells |
| Code screen icons | Refresh (E72C), Copy (E8C8) |
| Settings | A resizable `SettingsWindow` with a `TitleBar`, Mica, and `NavigationView` pages for Profile, General, Appearance, and About. Group rows under short section headings; use Community Toolkit `SettingsCard`, `ToggleSwitch`, and `ComboBox`, with `SettingsExpander` for related rows. The own-avatar picker stays in this window. |
| Theme / emoji categories | Community Toolkit `Segmented` |
| Emoji picker | `GridView`; `FlipView` + `PipsPager` if paging reads better |
| Unlink confirm | `ContentDialog` with our buttons ordered main-right; check it fits the small window |
| Notices | `InfoBar` |
| Notifications | App notifications (`AppNotificationBuilder`) |

Build the Windows app to validate the current WinUI APIs and XAML.
