#!/bin/sh
set -eu
cd "$(dirname "$0")"
export CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang"

release_build=0
test_build=0
trial_build=0
if [ "${LITTLEHEARTS_RELEASE:-0}" = 1 ]; then release_build=1; fi
if [ "${LITTLEHEARTS_TEST_BUILD:-0}" = 1 ]; then test_build=1; fi
if [ "${LITTLEHEARTS_TRIAL:-0}" = 1 ]; then trial_build=1; fi
if [ "$release_build" = 1 ] && [ "$test_build" = 1 ]; then
    echo "LITTLEHEARTS_RELEASE and LITTLEHEARTS_TEST_BUILD cannot be used together." >&2
    exit 1
fi
if [ "$release_build" = 1 ] && [ "$trial_build" = 1 ]; then
    echo "LITTLEHEARTS_TRIAL and LITTLEHEARTS_RELEASE cannot be used together." >&2
    exit 1
fi
if [ "$test_build" = 1 ] && [ "$trial_build" = 1 ]; then
    echo "LITTLEHEARTS_TRIAL and LITTLEHEARTS_TEST_BUILD cannot be used together." >&2
    exit 1
fi

version=$(sed 's/^[[:space:]]*//;s/[[:space:]]*$//' "$PWD/../VERSION")
if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
    echo "../VERSION must contain a version in X.Y.Z form." >&2
    exit 1
fi

configuration=release
build_path="$PWD/.cache/build-dev"
app="$PWD/dist/Little Hearts.app"
bundle_identifier=io.github.neelapatel.littlehearts.dev
display_name="Little Hearts"
if [ "$release_build" = 1 ]; then
    build_path="$PWD/.cache/build-release"
    bundle_identifier=io.github.neelapatel.littlehearts
elif [ "$test_build" = 1 ]; then
    configuration=debug
    build_path="$PWD/.cache/build-test"
    app="$PWD/dist-test/Little Hearts.app"
    rm -f "$PWD/dist-test/build-id"
elif [ "$trial_build" = 1 ]; then
    build_path="$PWD/.cache/build-trial"
    app="$PWD/dist-trial/Little Hearts Trial.app"
    bundle_identifier=io.github.neelapatel.littlehearts.trial
    display_name="Little Hearts Trial"
fi

set -- -c "$configuration" --disable-sandbox --cache-path "$PWD/.cache/swiftpm" \
    --build-path "$build_path" -debug-info-format none
if [ "$release_build" = 1 ]; then
    set -- "$@" --arch arm64 --arch x86_64 -Xswiftc -DLITTLEHEARTS_RELEASE
elif [ "$trial_build" = 1 ]; then
    set -- "$@" -Xswiftc -DLITTLEHEARTS_TRIAL
fi
swift build "$@"
bin_path=$(swift build "$@" --show-bin-path)

rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp "$PWD/../shared/icon/windows.svg" "$app/Contents/Resources/avatar.svg"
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
cp "$bin_path/LittleHearts" "$app/Contents/MacOS/LittleHearts"

label_suffix=
if [ "$release_build" != 1 ]; then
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
fi
bundle_version=$(git rev-list --count HEAD 2>/dev/null || printf '1')
[ -n "$bundle_version" ] || bundle_version=1
cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>LittleHearts</string><key>CFBundleIdentifier</key><string>$bundle_identifier</string><key>CFBundleName</key><string>$display_name</string><key>CFBundleDisplayName</key><string>$display_name</string><key>CFBundleIconName</key><string>AppIcon</string><key>CFBundleIconFile</key><string>AppIcon</string><key>CFBundlePackageType</key><string>APPL</string><key>CFBundleShortVersionString</key><string>$version</string><key>CFBundleVersion</key><string>$bundle_version</string><key>LSUIElement</key><true/><key>TrayBuildLabelSuffix</key><string></string><key>NSAppTransportSecurity</key><dict><key>NSAllowsLocalNetworking</key><true/></dict></dict></plist>
PLIST
if [ -n "$label_suffix" ]; then
    /usr/libexec/PlistBuddy -c "Set :TrayBuildLabelSuffix $label_suffix" "$app/Contents/Info.plist"
fi

# A release is signed ad-hoc: an Apple Development certificate would publish a personal email.
identity=${LITTLEHEARTS_SIGN_IDENTITY:-}
if [ -z "$identity" ] && [ "$release_build" != 1 ]; then
    identity=$(security find-identity -v -p codesigning 2>/dev/null | awk '/Apple Development/ { print $2; exit }')
fi
codesign --force --sign "${identity:--}" "$app"
if [ "$test_build" = 1 ]; then
    build_id=$(python3 -c 'from datetime import datetime, timezone; import os; print(datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S.%fZ") + "-" + str(os.getpid()))')
    printf '%s\n' "$build_id" > "$PWD/dist-test/build-id"
fi
