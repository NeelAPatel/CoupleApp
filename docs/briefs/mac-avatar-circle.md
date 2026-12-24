# Mac: translucent circle behind the menu bar avatar

Only edit files under `macos/`. Keep the diff small: another branch is changing the menu bar item and Settings.

- `AppDelegate.swift`, `avatarImage`: the circle behind the emoji is filled at a fixed 35% opacity (not a setting).
- Two new settings, stored in UserDefaults per profile like `menuBarWidthLimit` in `AppModel.swift`:
  - circle on/off, default on;
  - circle color, default `AppPalette.accent`.
- In `SettingsView.swift`, section "Menu bar": a `Toggle("Avatar circle")` and a SwiftUI
  `ColorPicker("Circle color", selection:, supportsOpacity: false)`, shown only while the toggle is on.
  Native controls only. Accessibility identifiers: `menuBarCircleToggle`, `menuBarCircleColorPicker`.
- With the circle off, draw the emoji larger (about 0.8 of the image size instead of 0.58) so it
  matches other menu bar icons. The unread heart badge stays.
- The status item redraws as soon as either setting changes.

Done when `swift build` and `swift test` pass in `macos/` (use a local cache path as `build-app.sh` does, with `--disable-sandbox`). Do not commit. Report briefly what changed.
