# Brief 1: timing logs for the pairing code

Symptom: on Windows a pairing code (should last 10 minutes) was replaced about 40 seconds after it was created, without Refresh being pressed. The cause is unknown. The PC clock was measured 0.5 s from true time. This run only adds logs. Do not fix or change behavior.

Scope (`windows/` only, plus `run-test.ps1`; no relay, shared or macOS changes):

- Using the existing `ClientLogEvent` / `RotatingFileClientLogger` (strict, allow-listed formatting), log:
  - `pair.create` sent, with who asked: `user` (a UI call) or `timer` (the expiry timer).
  - `pair.code` received: `expiresAt` in unix ms, local time in unix ms, and the computed wait in ms.
  - expiry timer fired.
  - expiry timer cancelled, if it can be told apart from other exceptions.
- Never log the code, tokens, keys or commitment.
- Add or adjust unit tests for the new formatting.
- In `run-test.ps1`, change the test profile, mutex name and test name from `copy-refresh` to `pair-expiry`.

Run `dotnet test windows/LittleHearts.Core.Tests`. Do not commit. Reply with a short list of changes and the test result.
