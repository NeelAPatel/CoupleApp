# Brief 76.1, round 2: review fixes

1. **Upgrade bug, serious.** `Storage.ReadAsync` now treats any state missing any `ClientData` property as damaged. A 1.0.2 state has no `KeptForReinstall` and no `keys.dat`, so upgrading would lose the pairing. Require only fields every released version wrote and that matter for pairing: `PrivateKey`, `PublicKey`, `PartnerKey`, `Token`, `Confirmed` (check with `git show v1.0.2:windows/LittleHearts.Core/Storage.cs`). Add a test loading a full 1.0.2-shaped state (no newer fields), and one per damaged shape (`{}`, missing token, confirmed without partner key).
2. **Relay test failures** (`npm test`): the stale-link sweep test fails because `alarm()` now runs cleanup only when `nextCleanup` is due. Simplify: run the link cleanup on every alarm (it is small), drop `nextCleanup`; `schedule()` picks the earliest of pairing heartbeat/expiry deadlines and, if links exist, one day ahead, and never delays an earlier alarm. The capacity test then fails on a UNIQUE constraint, probably leftover state; fix whichever is wrong without weakening assertions.
3. Add the missing tests: silent loss of either side before join, after join and after confirm cancels the pairing; pinging sockets survive; 100 unfinished attempts, 99 links plus pending, full at final confirm; a restored pairing the relay does not know resets the app; keep uninstall keeps the Run value and full uninstall deletes it; keep uninstall with damaged state and no copy keeps the files.
4. Make every Windows core test that failed for a real reason pass.

Node is at `node`; `server/node_modules` is installed. Run `node node_modules/vitest/vitest.mjs run` and `node node_modules/typescript/bin/tsc --noEmit` from `server/`. If the sandbox blocks a check, say so; I run it outside.

Update `76-pairing-win-report.md` in place (short, final state). Same limits as before.
