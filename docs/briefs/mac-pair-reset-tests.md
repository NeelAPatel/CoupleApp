# Tests: quitting or cancelling before the link resets both sides

Only edit `macos/Tests/CoupleCoreTests/IntegrationTests.swift`. Do not commit. Follow the existing style
(`COUPLE_RELAY_TEST`, `XCTSkip`, `waitFor`). No relay is available to you; just make `swift test` compile and pass.

Add one test that, for every case below, makes two real clients, gets to the stage, acts, and asserts that BOTH
end at the start: not paired, `pairingRole == nil`, no code, no emojis. Where a client quits (`stop()`), build a
new `Client` on the same secret and state stores, `start()` it, and assert on that one.
Stages: (a) code shown, nobody joined (one client only matters); (b) both see emojis; (c) creator confirmed only;
(d) joiner confirmed only.
Actions at each stage: creator quits, joiner quits, creator `cancelPairing()`, joiner `cancelPairing()`
(skip joiner actions in stage a).
Put the stage and action in each assertion message. Report under 6 lines.
