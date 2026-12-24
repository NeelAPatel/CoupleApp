# Mac: an unfinished pairing resets both sides

Work only in `macos/`. Do not commit. Match the Windows change (`git diff origin/dev...origin/claude/project-thread-4cares -- windows/LittleHearts.Core`). No relay change.

- Persist `pairingUnfinished` in the client state (absent decodes as false, so older pairs are never unlinked).
  Set it in `confirmPairing`. Clear it in `completeOwnProfile` (About you done or skipped) and whenever pairing is reset.
- `Client.init`: if it is set and a token is stored, do what the cancel-token branch of `cancelPairing` does
  (keep the token as cancel token, drop credentials and pairing data, keep local settings), so the next
  connect unlinks. This covers a crash or offline quit.
- New `Client.quit()`: if unfinished or a pairing attempt is open, `cancelPairing()`, then wait up to about
  2 s for `cancelPending` to clear. A finished pair is untouched.
- `stop()`, disconnect, reconnect and sleep must not unlink.
- App quit (`AppDelegate`): use `applicationShouldTerminate` with `.terminateLater`, await `quit()` and `stop()`,
  then reply true. It must never hang the quit.

Tests: unit tests in `ClientTests.swift` (old state without the field stays paired; unfinished restart sends
`hello` with the cancel token then `unlink`; finished restart stays paired; `stop()` sends no `unlink`).
In the existing reset test in `IntegrationTests.swift` add the stage "both confirmed, About you not done"
(quit via `quit()` then a new client; also a crash: no `quit()`, just `stop()` and a new client), expecting both
at the start; and a case where both completed About you, one quits and restarts, and both stay paired.
Run `swift test` in `macos/` (no relay available to you). Report under 8 lines.

## Second pass
The code is in place (see `git diff`). Still to do:
- Clear `pairingUnfinished` (and persist) in `pair.failed` and in `createPairing`'s cleanup of an unresolved
  confirmation; check `finishUnlink` clears it.
- In `applicationShouldTerminate`, reply after at most 3 s even if `quit()` or `stop()` stalls, and reply once.
- Add the tests listed above. Run tests with `swift test --disable-sandbox`; if the module cache is blocked,
  set `CLANG_MODULE_CACHE_PATH=$PWD/.cache/clang`.

## Third pass (tests only, unless a test shows a real bug)
The new rule is intended: a restart before About you resets the pairing. These tests restart a paired client
and now fail for that reason: `testAvatarChangesAndOverridesPersist`, `testPendingMessageResendsAfterReconnect`,
`testCreatorResolvesInterruptedConfirmationWithHello`, and in `IntegrationTests` the two profile tests and
`testTwoRealClientsPairExchangeHoldRestartAndUnlink`. Make the ones about other behaviour finish About you
(`completeOwnProfile`) on the client that restarts, or mark its stored state finished, without weakening their
assertions. The interrupted-confirmation test should now expect the reset (hello with cancel token, then unlink).
Then add the unit tests listed under "Tests" that are still missing.
