#!/bin/sh
set -eu
cd "$(dirname "$0")"
export CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang"
build_path="$PWD/.cache/build"
configuration=release
app="$PWD/dist/Little Hearts.app"
if [ "${LITTLEHEARTS_TEST_BUILD:-0}" = 1 ]; then
    configuration=debug
    app="$PWD/dist-test/Little Hearts.app"
    mkdir -p "$PWD/dist-test"
    rm -f "$PWD/dist-test/build-id"
    rm -rf "$app"
fi
swift build -c "$configuration" --disable-sandbox --cache-path "$PWD/.cache/swiftpm" --build-path "$build_path" -debug-info-format none
mkdir -p "$app/Contents/MacOS"
mkdir -p "$app/Contents/Resources"
cp "$PWD/../shared/icon/windows.svg" "$app/Contents/Resources/avatar.svg"
cp "$PWD/../shared/icon/fluent/"*.svg "$app/Contents/Resources/"
cp "$PWD/../shared/icon/fluent/LICENSE" "$app/Contents/Resources/FluentIcons-LICENSE"
catalog="$PWD/.cache/AppIcon.xcassets"
iconset="$catalog/AppIcon.appiconset"
rm -rf "$catalog"
mkdir -p "$iconset"
swift Scripts/make-icon.swift "$iconset" "$PWD/../shared/icon/mac-default.svg"
cat > "$iconset/Contents.json" <<'JSON'
{"images":[
{"filename":"icon_16x16.png","idiom":"mac","scale":"1x","size":"16x16"},
{"filename":"icon_16x16@2x.png","idiom":"mac","scale":"2x","size":"16x16"},
{"filename":"icon_32x32.png","idiom":"mac","scale":"1x","size":"32x32"},
{"filename":"icon_32x32@2x.png","idiom":"mac","scale":"2x","size":"32x32"},
{"filename":"icon_128x128.png","idiom":"mac","scale":"1x","size":"128x128"},
{"filename":"icon_128x128@2x.png","idiom":"mac","scale":"2x","size":"128x128"},
{"filename":"icon_256x256.png","idiom":"mac","scale":"1x","size":"256x256"},
{"filename":"icon_256x256@2x.png","idiom":"mac","scale":"2x","size":"256x256"},
{"filename":"icon_512x512.png","idiom":"mac","scale":"1x","size":"512x512"},
{"filename":"icon_512x512@2x.png","idiom":"mac","scale":"2x","size":"512x512"}
],"info":{"author":"xcode","version":1}}
JSON
rm -f "$app/Contents/Resources/LittleHearts.icns"
xcrun actool "$catalog" --compile "$app/Contents/Resources" --app-icon AppIcon --platform macosx \
    --minimum-deployment-target 26.0 --output-partial-info-plist "$PWD/.cache/actool-info.plist"
rm -f "$app/Contents/MacOS/LittleHearts"
cp "$build_path/$configuration/LittleHearts" "$app/Contents/MacOS/LittleHearts"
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
bundle_version=$(git rev-list --count HEAD 2>/dev/null || printf '1')
[ -n "$bundle_version" ] || bundle_version=1
cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>LittleHearts</string><key>CFBundleIdentifier</key><string>io.github.neelapatel.littlehearts</string><key>CFBundleName</key><string>Little Hearts</string><key>CFBundleDisplayName</key><string>Little Hearts</string><key>CFBundleIconName</key><string>AppIcon</string><key>CFBundleIconFile</key><string>AppIcon</string><key>CFBundlePackageType</key><string>APPL</string><key>CFBundleShortVersionString</key><string>0.1</string><key>CFBundleVersion</key><string>$bundle_version</string><key>LSUIElement</key><true/><key>TrayBuildLabelSuffix</key><string></string><key>NSAppTransportSecurity</key><dict><key>NSAllowsLocalNetworking</key><true/></dict></dict></plist>
PLIST
if [ -n "$label_suffix" ]; then
    /usr/libexec/PlistBuddy -c "Set :TrayBuildLabelSuffix $label_suffix" "$app/Contents/Info.plist"
fi
# Sign with your own certificate when there is one. An ad-hoc signature changes with every build,
# so the keychain would treat each build as a new app and ask for your password again.
identity=${LITTLEHEARTS_SIGN_IDENTITY:-$(security find-identity -v -p codesigning 2>/dev/null | awk '/Apple Development/ { print $2; exit }')}
codesign --force --sign "${identity:--}" "$app"
if [ "$configuration" = debug ]; then
    build_id=$(python3 -c 'from datetime import datetime, timezone; import os; print(datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S.%fZ") + "-" + str(os.getpid()))')
    printf '%s\n' "$build_id" > "$PWD/dist-test/build-id"
fi
