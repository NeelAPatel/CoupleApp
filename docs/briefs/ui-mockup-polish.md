# Brief: visual polish of `mockup/ui-v2/`

The behaviour works (pairing, messaging, settings). The look does not. Keep the behaviour and the `data-action` flow; rewrite markup and CSS as needed. Touch only `mockup/ui-v2/`; do not commit. Write CSS one declaration per line, grouped into `mac.css`, `win.css` and `shell.css`.

Found in a real browser at 1600x900:

1. **The two panels look identical apart from corner radius.** Make every control different per platform (render per-platform markup where needed):
   - **Windows:** use the Fluent elements already loaded by `fluent.js` (fluent-button, fluent-switch `checked`, fluent-textarea or fluent-text-input, fluent-dropdown > fluent-listbox > fluent-option, fluent-dialog > fluent-dialog-body, fluent-menu-list > fluent-menu-item). Today none are used. Read their values and events from the element, not from native inputs. Settings are SettingsCard rows: 16px line icon, label, control; 4px gaps between cards. Solid-enough acrylic (#2c2c2c dark, #f3f3f3 light, about 85% opaque), not blue glass. Pink is the accent (override the brand tokens).
   - **Mac:** SwiftUI on macOS 26: heavier translucency with a bright specular edge, capsule glass buttons, green-style SwiftUI switches tinted pink (no checkboxes), inset grouped form with hairline separators, pop-up buttons with up/down chevrons, segmented control for Theme, a popover arrow pointing at the menu bar item.
2. **Dark theme: the message card, reply box and six code boxes are pale grey/white.** Use dark fills with readable text; check every input in both themes.
3. **Notifications cover the panel.** macOS banner: top right with app icon, title, time; panel sits under the menu bar item, not under the banner. Windows toast: full Windows 11 layout (app icon, name, ×) stacked above the flyout, or shown only while the flyout is closed. Both auto-dismiss after 5s.
4. **Mac menu bar item sits in the middle.** It belongs on the right with the status icons, and the popover opens under it. The right-click menu opens directly under the item (Mac) or above the tray icon (Windows), and closes on outside click and Escape.
5. **Icons are text glyphs** (taskbar, menu bar, gear, Back, close). Use inline SVG: Windows logo, search, task view, folder, wifi, volume, battery, chevron; Apple-style wifi, battery, control centre.
6. **Fill the window.** At 1600x900 there is a blank band under the desktops. Desktops take the full viewport height and body background matches the theme all the way down. Style the Demo rail controls to match the dark/light shell.
7. The reply box has a browser resize handle: remove it. Buttons in a row share one height.
8. Settings must scroll inside the panel with a fixed header and thin themed scrollbar; the panel never exceeds the desktop.

Your sandbox cannot reach the CDN, so be careful with Fluent v3 attribute and event names and keep a plain-element fallback working. Syntax-check the JS. Report in under 10 lines.
