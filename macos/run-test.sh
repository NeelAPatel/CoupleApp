#!/bin/sh
set -eu
cd "$(dirname "$0")"
app="$PWD/dist-test/Little Hearts.app"
build_id_file="$PWD/dist-test/build-id"
if [ ! -x "$app/Contents/MacOS/LittleHearts" ] || [ ! -s "$build_id_file" ]; then
    echo "No test build. Run LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh first." >&2
    exit 1
fi
build_id=$(cat "$build_id_file")
case "$build_id" in
    *[!A-Za-z0-9._-]*|'') echo "No test build. Run LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh first." >&2; exit 1 ;;
esac
open -n --env "COUPLE_PROFILE=pairs-screens-$build_id" \
    --env "LITTLEHEARTS_TEST_NAME=Mac@pairs-screens" "$app"
