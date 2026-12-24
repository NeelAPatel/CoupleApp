#!/usr/bin/env bash
# Starts a throwaway relay on this machine, runs the given command, then stops the relay.
# The tests never touch the live or test relay on Cloudflare.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
log="$(mktemp)"

(cd "$root/server" && exec node node_modules/wrangler/bin/wrangler.js dev --port 8787) >"$log" 2>&1 &
relay=$!
trap 'kill "$relay" 2>/dev/null || true' EXIT

for _ in $(seq 1 60); do
  if curl -s -o /dev/null http://127.0.0.1:8787/; then ready=1; break; fi
  kill -0 "$relay" 2>/dev/null || break
  sleep 1
done
if [ -z "${ready:-}" ]; then
  echo "The local relay did not start:"
  cat "$log"
  exit 1
fi

export LITTLEHEARTS_TEST_RELAY=ws://127.0.0.1:8787/ws
export COUPLE_RELAY_TEST=ws://127.0.0.1:8787/ws
"$@"
