#!/usr/bin/env bash
# Pairs the real Mac client with the real Windows client on this Mac, in both directions.
# Run it through with-local-relay.sh. It needs Swift and the .NET SDK.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
here="$root/.github/scripts"
export LITTLEHEARTS_CROSS_DIR="$(mktemp -d)"

# Build first, so neither side times out waiting for the other to compile.
swift build --build-tests --package-path "$root/macos"
dotnet build "$root/windows/LittleHearts.Core.Tests" -c Release

"$here/no-skips.sh" dotnet test "$root/windows/LittleHearts.Core.Tests" -c Release --no-build \
  --filter "FullyQualifiedName~CrossPlatformTests" &
windows=$!
status=0
"$here/no-skips.sh" swift test --skip-build --package-path "$root/macos" --filter CrossPlatformTests || status=1
wait "$windows" || status=1
exit "$status"
