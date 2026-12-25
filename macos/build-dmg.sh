#!/bin/sh
set -eu
cd "$(dirname "$0")"

# LITTLEHEARTS_DMG_TEST=1 makes a local quick-test installer: test relay, separate app data, -test name.
suffix=
if [ "${LITTLEHEARTS_DMG_TEST:-0}" = 1 ]; then
    suffix=-test
    LITTLEHEARTS_RELEASE=0 LITTLEHEARTS_TEST_BUILD=0 LITTLEHEARTS_TRIAL=0 sh "$PWD/build-app.sh"
else
    LITTLEHEARTS_RELEASE=1 sh "$PWD/build-app.sh"
fi
version=$(sed 's/^[[:space:]]*//;s/[[:space:]]*$//' "$PWD/../VERSION")
if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
    echo "../VERSION must contain a version in X.Y.Z form." >&2
    exit 1
fi

stage="$PWD/.cache/dmg-stage"
app="$PWD/dist/Little Hearts.app"
dmg="$PWD/dist/LittleHearts-$version$suffix.dmg"
trap 'rm -rf "$stage"' EXIT HUP INT TERM
mkdir -p "$PWD/dist"
rm -rf "$stage" "$dmg"
mkdir -p "$stage"
ditto "$app" "$stage/Little Hearts.app"
ln -s /Applications "$stage/Applications"
hdiutil create -ov -volname "Little Hearts" -srcfolder "$stage" -format UDZO "$dmg"
