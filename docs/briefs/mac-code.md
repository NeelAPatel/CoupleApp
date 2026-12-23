# Brief: 6-character code and support ID (Mac)

`shared/protocol.md` may not show this yet; build to this contract:
- Pairing code: 6 characters (was 8), same alphabet, shown `XXX-XXX`. Accept any case, with or without hyphen and spaces.
- `pair.done` and `ready` may carry `supportId` (the 6-character code, no hyphen). It may be absent. Save it with the pairing, keep an already saved one if absent, delete it on unlink.
- Show it in the dropdown as `Support ID: XXX-XXX` when known (selectable). Put it in the log header of "Send log" (it is not a secret; never log pairing codes during pairing).
- Update the UI's code entry and tests; test supportId present and absent.

The integration test must still pass against the current local relay, which may still issue 8-character codes: in the client, do not reject the code the relay returns by length.

Done: `bash macos/build-app.sh` passes and tests pass with
`CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos`.
Do not commit. Report in under 10 lines.
