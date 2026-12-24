# Report: Mac banner icon and bigger icon

- Icon is now compiled with actool (Assets.car + AppIcon.icns, CFBundleIconName), plus a bundle version.
- Hearts enlarged in all SVGs; windows.ico and windows-256.png regenerated.
- NOT fixed yet: the test notification banner still shows the placeholder, after re-registering, restarting
  usernoted/NotificationCenter/iconservicesagent, clearing the user icon cache, and running a copy from
  ~/Applications. NSWorkspace returns the right icon. Next check: after a Mac restart.
- Codex's sandbox cannot see the signing identity, so its builds are ad-hoc and trigger the keychain
  prompt. Run macos/build-app.sh outside the sandbox.
