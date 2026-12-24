# Mac profile sync report

- `macos/Sources/CoupleCore/{Client,Crypto,Messages,Storage}.swift`: added per-connection profile capability handling, matching profile AES-GCM/AAD and JSON encoding, first-completion and reconnect sends, receive validation, timestamp ordering, and persisted/reset `PartnerProfileAt`.
- `macos/Sources/CoupleApp/{AppModel,PairingViews}.swift`: saved About you fields together, kept later edits message-driven, and updated the About you copy.
- `macos/Tests/CoupleCoreTests/{Client,Crypto,Integration,Storage}Tests.swift`: added vector, capability, completion, reconnect, stale-message, override, unlink, persistence, and relay hold/restart coverage.
- Tests: `swift test --disable-sandbox` with caches under `macos/.cache` — 45 tests, 0 failures, 3 relay integration tests skipped. Release `swift build` passed.
- Relay integration could not run: `npm run dev` was blocked by the sandbox when Wrangler tried to bind `127.0.0.1:9229`. No protocol differences found. .NET 10.0.403 is available; the shared profile vector passed, while Windows-side tests were not run in this Mac-only scope.

Checked afterwards by Claude, against a local relay from this branch:
- `swift test`: 45 tests, 0 failures, none skipped. Server: 14 passed, typecheck passed. Test build succeeded.
- Temporary Swift client + Windows Core (.NET, on the Mac) exchange: paired, then each side got the other's name and avatar after being offline during About you, with no message. Harness removed afterwards. The Windows app itself was not run.
- Change after Codex: Settings "Your profile" save uses `completeOwnProfile`, so it still marks About you complete as before; `updateOwnProfile` was removed.
- The live relay does not have profile support until deployed.
