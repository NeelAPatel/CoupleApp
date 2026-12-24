# Brief: do the tests notice broken code? (relay + Windows)

Read CLAUDE.md, docs/plan.md, shared/protocol.md, then server/src, windows/LittleHearts.Core, windows/LittleHearts (DpapiStorage and storage paths) and their tests. Work only inside this worktree.

## Environment
- A LOCAL relay (wrangler dev, hot reloads server/src) is already running at ws://127.0.0.1:8797/ws. Set LITTLEHEARTS_TEST_RELAY and COUPLE_RELAY_TEST to it. Never use any relay on the internet, never deploy, never log in to Cloudflare. Install nothing.
- Relay tests: in server/, `npm test` (node is at the path in the NODE_DIR env var; put it on PATH). Also `npm run typecheck`.
- Windows: `dotnet test windows/LittleHearts.Core.Tests -c Release --no-restore --filter "FullyQualifiedName!~CrossPlatformTests"` and `dotnet test windows/LittleHearts.Avatar.Tests -c Release --no-restore`. CrossPlatformTests need a Mac: report them as not run.
- A skipped test counts as a failure. Report pass/fail/skip counts.
- After editing server/src, wait until the local relay has reloaded before running Windows relay tests.

## Task
1. Clean baseline: all suites above. If anything fails or skips, report it before going on.
2. Make about 10 to 12 critical breaks ONE AT A TIME in product code (not tests). After each: run the relevant tests; if none fails, run every suite before calling it missed. Then restore with `git checkout -- <file>` and confirm `git status` shows no product change. Caught only if a test fails because of that break (not a compile error or flake).
   Cover at least: bad code accepted; expired code accepted; third device joins a pair; plaintext accepted; wrong key or nonce accepted; tamper check removed; unlink leaves link data/held message; unlink stops only one side; relay delivers to another pair; relay delivers back to the sender; held message not latest-only or not deleted after delivery; saved data lost on update (changed storage path, key name, file format or DPAPI entropy, so an existing pairing is lost). Add others you judge critical (e.g. emoji confirmation skipped, dead-link removal, secrets written to logs, code reusable).
3. For each missed break, write a better test, and verify it FAILS with the break and PASSES without it. Leave those new tests in the tree (test files only). Storage-format tests should pin literal bytes/names written by today's code so a later change is noticed. If the code under test cannot be reached from a test project without changing product code (e.g. it lives in the WinUI app project), say so instead of changing product code, unless a test can link the source file the way Avatar.Tests does.
4. Finish with every suite passing on unmodified product code. `git diff` must contain only tests (and test project files).

Do not commit, push or merge.

## Report
Write docs/briefs/sabotage-test-win-report.md, short: table of break (file) | caught yes/no | test name (Server or Windows); baseline and final counts with skips; new tests and what each pins, with the proof they fail under the break; things in these areas that cannot be tested on this PC.
