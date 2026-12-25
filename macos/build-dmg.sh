#!/bin/sh
set -eu
cd "$(dirname "$0")"

name="Little Hearts Developer"
suffix="-Developer"
if [ "${LITTLEHEARTS_PUBLIC:-0}" = 1 ]; then
    name="Little Hearts"
    suffix=""
fi
sh "$PWD/build-app.sh"
version=$(sed 's/^[[:space:]]*//;s/[[:space:]]*$//' "$PWD/../VERSION")
if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
    echo "../VERSION must contain a version in X.Y.Z form." >&2
    exit 1
fi

stage="$PWD/.cache/dmg-stage"
app="$PWD/dist/$name.app"
dmg="$PWD/dist/LittleHearts$suffix-$version.dmg"
trap 'rm -rf "$stage"' EXIT HUP INT TERM
mkdir -p "$PWD/dist"
rm -rf "$stage" "$dmg"
mkdir -p "$stage"
ditto "$app" "$stage/$name.app"
ln -s /Applications "$stage/Applications"
hdiutil create -ov -volname "$name" -srcfolder "$stage" -format UDZO "$dmg"
