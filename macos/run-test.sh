#!/bin/sh
set -eu
cd "$(dirname "$0")"
app="$PWD/dist-test/Little Hearts Developer.app"
build_id_file="$PWD/dist-test/build-id"
if [ ! -x "$app/Contents/MacOS/LittleHeartsDeveloper" ] || [ ! -s "$build_id_file" ]; then
    echo "No test build. Run LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh first." >&2
    exit 1
fi
build_id=$(cat "$build_id_file")
case "$build_id" in
    *[!A-Za-z0-9._-]*|'') echo "No test build. Run LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh first." >&2; exit 1 ;;
esac
# Name the sender after this worktree, or after the branch in the main checkout (none on main).
top=$(git rev-parse --show-toplevel)
if [ "$(git rev-parse --absolute-git-dir)" != "$(git rev-parse --path-format=absolute --git-common-dir)" ]; then
    name=$(basename "$top")
else
    name=$(git branch --show-current)
fi
set --
if [ "${LITTLEHEARTS_DEBUG:-}" = "1" ]; then
    set -- "$@" --env "LITTLEHEARTS_DEBUG=1"
fi
case "$name" in ''|main) ;; *) set -- "$@" --env "LITTLEHEARTS_TEST_NAME=Mac@$name" ;; esac
profile=$(printf '%s' "${name:-test}" | tr -c 'A-Za-z0-9._-' '-')
open -n --env "COUPLE_PROFILE=$profile-$build_id" "$@" "$app"
