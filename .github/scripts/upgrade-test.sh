#!/usr/bin/env bash
# For every released version: pair with that version's code, then open the same saved files
# with the current code and check the pairing is still there. Run it through with-local-relay.sh.
# Usage: upgrade-test.sh windows|mac   (needs the release tags: git fetch --tags)
# This checks saved data. It does not run the installers.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
platform="${1:?windows or mac}"
tags="$(git -C "$root" tag --list 'v[0-9]*' | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' || true)"
[ -n "$tags" ] || { echo "::error::No release tags found."; exit 1; }

run() { # source-folder phase
  if [ "$platform" = windows ]; then
    cp "$root/.github/upgrade/UpgradeTests.cs" "$1/windows/LittleHearts.Core.Tests/"
    (cd "$1" && LITTLEHEARTS_UPGRADE_PHASE="$2" "$root/.github/scripts/no-skips.sh" \
      dotnet test windows/LittleHearts.Core.Tests -c Release --filter 'FullyQualifiedName~UpgradeTests')
  else
    cp "$root/.github/upgrade/UpgradeTests.swift" "$1/macos/Tests/CoupleCoreTests/"
    (cd "$1" && LITTLEHEARTS_UPGRADE_PHASE="$2" "$root/.github/scripts/no-skips.sh" \
      swift test --package-path macos --filter UpgradeTests)
  fi
}

current="$(mktemp -d)/current"
git -C "$root" worktree add --quiet --detach "$current" HEAD
for tag in $tags; do
  echo "== Upgrade from $tag"
  old="$(mktemp -d)/old"
  git -C "$root" worktree add --quiet --detach "$old" "$tag"
  export LITTLEHEARTS_UPGRADE_DIR="$(mktemp -d)"
  if command -v cygpath >/dev/null; then LITTLEHEARTS_UPGRADE_DIR="$(cygpath -m "$LITTLEHEARTS_UPGRADE_DIR")"; fi
  run "$old" old
  run "$current" new
done
