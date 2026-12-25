# 76.2 A and B (narrow follow-up)
Read `docs/briefs/76-mac-sturdiness.md` (rules apply, including no computer use). Do ONLY A and B. D is done; C comes later. Do not commit.
Do not stop after analysis: write the code and tests.
1. A: read `macos/Sources/CoupleCore/Storage.swift` and the load/save/cleanup/keep-pairing paths in `Client.swift` and `LocalDataCleanup.swift`. For each of state file, secrets file, key backup: truncated, garbage, and unreadable. Write a failing test for each case that loses the pairing, then fix.
2. B: compare `git show v1.0.3:macos/Sources/CoupleCore/Storage.swift` and `Client.swift`. Test: 1.0.4+ writes a backup; an older app unlinks and/or pairs again (leaving what 1.0.3 really leaves); the newer app must not restore the old pairing. Fix.

Running tests in this sandbox:
`CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --package-path macos --cache-path $PWD/macos/.cache/swiftpm --skip CrossPlatformTests --skip UpgradeTests`
For the local relay set `XDG_CONFIG_HOME=$PWD/server/.wrangler/config WRANGLER_REGISTRY_PATH=$PWD/server/.wrangler/registry WRANGLER_SEND_METRICS=false` and wrap with `.github/scripts/with-local-relay.sh`.

Replace the A and B lines in `docs/briefs/76-mac-sturdiness-report.md` with what you changed, how reproduced, and test results.
