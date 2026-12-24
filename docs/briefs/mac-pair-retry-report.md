Updated pairing cleanup so rejected or disconnected attempts don’t send a stale `pair.cancel`, while preserving attempts awaiting confirmation. Added retry and cancel tests for both cases.

`swift test --disable-sandbox` passed: 47 tests, 0 failures. Four relay integration tests were skipped because no relay was configured.
Checked by Claude: item 3 was already handled by the existing disconnect code, and the added
`awaitingPairingResolution` condition could leave the confirm screen up, so it was reverted.
