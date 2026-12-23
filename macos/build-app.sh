#!/bin/sh
set -eu
cd "$(dirname "$0")"
export CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang"
build_path="$PWD/.cache/build"
swift build -c release --disable-sandbox --cache-path "$PWD/.cache/swiftpm" --build-path "$build_path" -debug-info-format none
app="$PWD/dist/Little Hearts.app"
mkdir -p "$app/Contents/MacOS"
rm -f "$app/Contents/MacOS/LittleHearts"
cp "$build_path/release/LittleHearts" "$app/Contents/MacOS/LittleHearts"
cat > "$app/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleExecutable</key><string>LittleHearts</string><key>CFBundleIdentifier</key><string>io.github.neelapatel.littlehearts</string><key>CFBundleName</key><string>Little Hearts</string><key>CFBundleDisplayName</key><string>Little Hearts</string><key>CFBundlePackageType</key><string>APPL</string><key>LSUIElement</key><true/><key>NSAppTransportSecurity</key><dict><key>NSAllowsLocalNetworking</key><true/></dict></dict></plist>
PLIST
codesign --force --sign - "$app"
