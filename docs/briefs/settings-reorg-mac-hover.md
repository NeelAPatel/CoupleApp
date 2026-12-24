# Mac Settings: System tab and animation hover previews

Work only in this worktree, under `macos/`. Small change, standard SwiftUI, no new abstractions.

1. `macos/Sources/CoupleApp/SettingsView.swift`: rename the "General" settings tab to "System". Keep its `gearshape` icon. Change no other icon. Rename `SettingsGeneralView` to `SettingsSystemView`.
2. `macos/Sources/CoupleApp/AnimationsSettingsView.swift`, `AnimationTile`:
   - While the pointer is over a tile, the picture inside that tile plays its animation from 0 to `style.duration`, waits 0.25 s, and repeats. Each hover starts from the beginning.
   - When the pointer leaves, it stops and shows the still picture again (`style.previewTime`). Only the hovered tile moves, and tiles that are not hovered must not redraw on a timer.
   - Use `onHover` and `TimelineView(.animation(...))`. Reuse `AnimationArtwork` (in `Animations.swift`); read it to see what `time` and `anchorY` mean, and how the live overlay drives it, so the loop looks like the real animation inside the small tile.
   - Honour Reduce Motion the same way the app already does.
   - Click still calls `play`; the checkbox is unchanged.
3. Build with `swift build --disable-sandbox` and run `swift test --disable-sandbox` in `macos/` (use a cache path inside `macos/.cache`). Don't launch the app, don't commit, don't run `build-app.sh`.

Reply with a short report: files changed, build and test results, anything you could not do.
