# Do the tests notice broken code? Relay and Windows

Codex (Terra, medium) did the relay breaks. It declined the encryption part, so Claude did the rest.
Breaks were applied one at a time and restored. Only test files and one test project differ from dev.
Relay tests ran against a local relay. CrossPlatformTests need a Mac and were not run.

Baseline: relay 14, core 71, avatar 14 passed, 0 skipped.
With the new tests: relay 16, core 76, avatar 15 passed, 0 skipped. Typecheck passed.

| Break | Caught by the old tests | Test |
| --- | --- | --- |
| Wrong or old code accepted | Yes | Server: rejects wrong, reused and refreshed codes |
| Expired code accepted | Yes | Server: expires attempts and cancels on disconnect |
| Third device reuses a code | Yes | Server: rejects wrong, reused and refreshed codes |
| Pair completes on one confirmation | Yes | Server: pairs, delivers online... (and 4 more) |
| Client confirms the emoji by itself | Yes, incidentally | Windows: relay tests (no test asserts it directly) |
| Joiner accepts a key that does not match the commitment | **No** | new Windows: JoinerRejectsAKeyThatDoesNotMatchTheCommitment |
| Client sends plaintext | Yes | Windows: RelayTests, PreferencesTests |
| Client shows a forged or undecryptable message | **No** | new Windows: ForgedOrPlaintextMessagesAreNeverShown |
| Key ignores the partner's key | Yes | Windows: RelayTests, PreferencesTests |
| Fixed nonce | **No** | new Windows: EverySealUsesAFreshNonce |
| Sender and message id not authenticated | Yes | Windows: CryptoTests vectors |
| Server accepts a non-base64 box | Yes | Server: rejects malformed and oversized frames |
| Unlink keeps keys on this side | Yes | Windows: PreferencesTests, RelayTests |
| Partner's unlink keeps keys | Yes | Windows: RelayTests, PairResetTests |
| Server unlink keeps the held message | Yes, indirectly | Server: stale-link sweep; now also asserted directly |
| Server unlink tells only one side | Yes | Server: stores profiles separately... |
| Delivered to the sender instead of the partner | Yes | Server: pairs, delivers online... |
| Extra copy to the sender | Yes | Server: pairs, delivers online... |
| Extra copy to another pair | **No** | new Server: does not deliver a message to an unrelated pair |
| Old held message kept instead of latest | Yes | Server: pairs, delivers online... |
| Held message not deleted after acknowledgement | **No** | new Server: deletes the held message when its recipient acknowledges it |
| Saved field renamed | **No** | new Windows: SavedFieldNamesFromThisVersionStillLoad |
| Saved file framing changed | Yes | Windows: PreferencesTests storage round trip |
| DPAPI entropy added | **No** | new Windows: ReadsAndWritesTheSameFormatAsThisVersion |
| Saved file name `state.dat` changed | **No** | none: see below |

Each new test was run with its break (fails) and without it (passes).

## Not testable on this PC without changing product code
- The `state.dat` name and folder are chosen inside `App.xaml.cs` (WinUI startup). Moving that into
  a small linked file would let a test pin it.
- A real update over an installed copy, and anything involving the Mac app.
- Not broken on purpose this round: the 30-day dead-link removal and secrets written to logs.
