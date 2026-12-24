# Mac: pairing must work again after a rejected code

Work only in `macos/`. Do not commit, do not switch branches, do not touch `server/`.

## Bug (reproduced against a local relay)
After the relay rejects a code (`bad_code`), `Client` still holds `pairing`. The next `joinPairing`
(and `cancelPairing`, the Back button) sends `pair.cancel` although the relay has no open attempt.
The relay answers `error bad_request` and the client closes the socket.

## Fix, as small as possible, in `macos/Sources/CoupleCore/Client.swift`
1. On `error` with `bad_code` or `full`, drop the private `pairing` attempt. Leave `state.pairingRole`
   as it is: the app's screens depend on it.
2. `cancelPairing` sends `pair.cancel` only when an attempt is open (`pairing != nil`). It must still
   reset the pairing state as it does now.
3. When the connection drops, drop an unconfirmed attempt too (not when `awaitingPairingResolution`),
   because the relay forgets it. If that leaves the screen showing a dead code or emojis, clear those
   state fields the same way `pair.failed` does.

## Tests
Add unit tests to `macos/Tests/CoupleCoreTests/ClientTests.swift` using `FakeTransport`: after `bad_code`,
both a second `joinPairing` and `cancelPairing` send no `pair.cancel`; and the same after a reconnect.
`IntegrationTests.testRejectedCodeThenGoodCodeConnects` is already written; leave it.
Run `swift test` in `macos/`. No network access is needed or expected.

## Report
Under 10 lines: what changed and the test result.
