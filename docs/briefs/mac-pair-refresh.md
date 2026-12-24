# Mac: the code refreshed at expiry must be joinable

Work only in `macos/`. Do not commit or switch branches. Keep it minimal.

## Bug (seen on the real relay)
`keepaliveLoop` calls `createPairing()` once the code has expired. The relay, on receiving `pair.create`,
first expires old pairs and sends `pair.failed` `expired` for the old one, then `pair.code` for the new one.
The `pair.failed` handler in `Client.swift` clears `pairing`, so the new code shows but `pair.joined` is
ignored and a partner gets no answer.

## Fix (`macos/Sources/CoupleCore/Client.swift`, `pair.failed`)
- `expired` while the current attempt is a creator still waiting for its code (`expiresAt == nil`):
  it is about the old code. Ignore it; no error, state unchanged.
- `expired` for a creator that has a code and no partner yet (relay noticed first): request a new code
  with `createPairing()`, without publishing a state that drops `pairingRole` (the screen must stay).
  A following `pair.code` must be joinable.
- Every other `pair.failed` behaves as now.

## Tests
In `ClientTests.swift` with `FakeTransport`, cover both orders: after the new `pair.code`, a `pair.joined`
with a valid key produces `pair.reveal`, and no error remains. Run `swift test` in `macos/`.

## Report
Under 8 lines.
