# Mac: notification banner shows the placeholder icon

Dock and Finder show the new icon, but the notification banner shows macOS's generic grid.
macos/Scripts/make-icon.swift packs the .icns by hand (no ic11-ic14 retina entries, PNG in icp4/icp5),
and Info.plist has only CFBundleIconFile.

Do, keeping it small:
- Build the icon with Apple's tools: render the PNG sizes from shared/icon/mac-default.svg into an
  AppIcon.appiconset in a temporary asset catalog (16,32,128,256,512 at 1x and 2x, with Contents.json),
  compile it with `xcrun actool` (--app-icon AppIcon, --platform macosx, minimum deployment target from
  macos/Package.swift, --output-partial-info-plist), and put Assets.car and AppIcon.icns in Contents/Resources.
- Info.plist: CFBundleIconName=AppIcon and CFBundleIconFile=AppIcon.
- Remove the hand-rolled icns writer and any stale LittleHearts.icns left in dist.
- Change only macos/build-app.sh and macos/Scripts/make-icon.swift. Do not commit.
- Run macos/build-app.sh and report the files in Contents/Resources. If the sandbox blocks actool or signing, say so.
