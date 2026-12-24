#!/bin/sh
set -eu
cd "$(dirname "$0")"
export CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang"
build_path="$PWD/.cache/build"
swift build -c release --disable-sandbox --cache-path "$PWD/.cache/swiftpm" --build-path "$build_path" -debug-info-format none
app="$PWD/dist/Little Hearts.app"
mkdir -p "$app/Contents/MacOS"
mkdir -p "$app/Contents/Resources"
iconset="$PWD/.cache/LittleHearts.iconset"
rm -rf "$iconset"
swift Scripts/make-icon.swift "$app/Contents/Resources/LittleHearts.icns" "$iconset" "$PWD/../shared/icon/mac-default.svg"
rm -f "$app/Contents/MacOS/LittleHearts"
cp "$build_path/release/LittleHearts" "$app/Contents/MacOS/LittleHearts"
label_suffix=
git_top=$(git rev-parse --show-toplevel 2>/dev/null || true)
if [ -n "$git_top" ]; then
    git_dir=$(git rev-parse --absolute-git-dir 2>/dev/null || true)
    git_common=$(git rev-parse --path-format=absolute --git-common-dir 2>/dev/null || true)
    if [ -n "$git_dir" ] && [ "$git_dir" != "$git_common" ]; then
        label_suffix=" (worktree: $(basename "$git_top"))"
    else
        branch=$(git branch --show-current 2>/dev/null || true)
        if [ -n "$branch" ] && [ "$branch" != main ]; then label_suffix=" ($branch)"; fi
    fi
fi
cat > "$app/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>LittleHearts</string><key>CFBundleIdentifier</key><string>io.github.neelapatel.littlehearts</string><key>CFBundleName</key><string>Little Hearts</string><key>CFBundleDisplayName</key><string>Little Hearts</string><key>CFBundleIconFile</key><string>LittleHearts</string><key>CFBundlePackageType</key><string>APPL</string><key>LSUIElement</key><true/><key>TrayBuildLabelSuffix</key><string></string><key>NSAppTransportSecurity</key><dict><key>NSAllowsLocalNetworking</key><true/></dict></dict></plist>
PLIST
if [ -n "$label_suffix" ]; then
    /usr/libexec/PlistBuddy -c "Set :TrayBuildLabelSuffix $label_suffix" "$app/Contents/Info.plist"
fi
# Sign with your own certificate when there is one. An ad-hoc signature changes with every build,
# so the keychain would treat each build as a new app and ask for your password again.
identity=${LITTLEHEARTS_SIGN_IDENTITY:-$(security find-identity -v -p codesigning 2>/dev/null | awk '/Apple Development/ { print $2; exit }')}
codesign --force --sign "${identity:--}" "$app"
