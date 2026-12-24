# Mac default avatar report

Changed the Mac client and message handling, avatar views, menu bar and animations, notifications, profile editors, build script, and core tests. The build script bundles the no-plate heart SVG. The follow-up restores emoji sizes, caches the image, fixes partner editor switching and removal, and adds message and persistence tests.

`swift test` passed: 28 tests, 0 failures, 1 skipped (live relay integration). `swift build -c release` passed with the build script's cache paths and `-debug-info-format none`. Both used `--disable-sandbox`.

The app was not launched, so visual appearance and editor interactions were not checked. No live relay, keychain, or saved app data was used.
