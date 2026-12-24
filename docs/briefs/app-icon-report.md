# App icon report

- Windows executable icon now uses `shared/icon/windows.ico`.
- Panel and Settings windows load the ICO from the output folder; Settings title bar uses it too.
- Tray uses the ICO frame matching the current small-icon dimensions at system DPI.
- Windows output includes `windows.ico` and `windows-256.png` from the shared assets.
- macOS icon generation draws `shared/icon/mac-default.svg` at each generated size and errors if AppKit cannot load it.
- `git diff --check`: passed.
- Windows Release build (run by Claude, outside the sandbox): 0 warnings, 0 errors.
- Core tests: 41 passed, 4 relay tests skipped.
- macOS Swift build: not run; unavailable in this environment.
- Claude launched a test profile: stayed running and connected. Mac still unbuilt.
