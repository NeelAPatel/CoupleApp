# Bigger icon, and a bundle version on Mac

1. shared/icon/windows.svg and mono.svg: group transform becomes
   `translate(512 512) scale(1.75) translate(-512 -550)`.
2. shared/icon/mac-default.svg and mac-dark.svg: wrap the heart shapes only (not the plate) in an extra
   `translate(512 512) scale(1.22) translate(-512 -550)`. Keep mac-layer-left/right.svg consistent.
3. Regenerate shared/icon/windows.ico (16,20,24,32,40,48,64,256) and windows-256.png from windows.svg.
   Check nothing clips at 16px.
4. macos/build-app.sh: add CFBundleShortVersionString 0.1 and CFBundleVersion =
   `git rev-list --count HEAD` (fallback 1) to Info.plist.

Do NOT run macos/build-app.sh or launch any app (the sandbox signs ad-hoc). Do not commit.
Report what you changed and how you checked 16px.
