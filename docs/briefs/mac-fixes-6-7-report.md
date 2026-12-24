Implemented both fixes and wrote the report.

- The clear button fades in on hover or keyboard focus, keeps its layout space, and remains in the accessibility tree while transparent.
- The Quit label reads its Git-derived suffix from the app’s Info.plist. Its identifier stays `statusMenu-Quit Little Hearts`.
- `sh macos/build-app.sh` succeeded; the plist contains `(worktree: mac-fixes-67)`.
- `swift test` could not run: the sandbox blocked access to the Swift clang module cache, and a retry with a writable cache hit a sandbox error.
Claude, outside the sandbox: swift test passed (19 run, 1 skipped), the app builds, and an accessibility probe showed a zero-opacity button with accessibilityHidden(false) stays in the tree (without it, it is dropped).
