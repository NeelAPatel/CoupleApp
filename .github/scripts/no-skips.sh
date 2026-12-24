#!/usr/bin/env bash
# Runs a test command and fails if any test was skipped or if no test ran at all.
set -euo pipefail
log="$(mktemp)"
"$@" 2>&1 | tee "$log"
if grep -qE 'Skipped: +[1-9]|[1-9][0-9]* tests? skipped' "$log"; then
  echo "::error::Some tests were skipped. Every test must run in CI."
  exit 1
fi
if ! grep -qE 'Passed: +[1-9]|Executed [1-9][0-9]* tests?' "$log"; then
  echo "::error::No tests ran."
  exit 1
fi
