#!/usr/bin/env bash
# Formats the code. Usage: format.sh windows|mac
set -euo pipefail
cd "$(dirname "$0")/../.."
case "${1:?windows or mac}" in
  windows)
    # "whitespace --folder" needs no project restore and only changes layout.
    dotnet format whitespace windows --folder ;;
  mac)
    swift format -i -r macos/Sources macos/Tests ;;
esac
