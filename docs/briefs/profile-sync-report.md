# Profile sync report

Status: complete on Windows and relay; not deployed, Mac not implemented.

- `server/src/relay.ts` (stage 1): profile storage, delivery, capability flags, and link cleanup.
- `server/test/relay.test.ts`: capability, offline storage, redelivery, held-message coexistence, pre-link rejection and unlink cleanup coverage.
- `windows/LittleHearts.Core/Crypto.cs`, `Frame.cs`, `Storage.cs`, `CoupleClient.cs`: profile encryption, capability tracking, setup/ready sending and timestamp-based receipt.
- `windows/LittleHearts.Core.Tests/CryptoTests.cs`: profile vector test.
- `shared/protocol.md`, `shared/testvectors.json`, `server/scripts/make-vectors.mjs`: contract and profile vector.

Verification: Core tests 50 passed, 8 skipped; Windows Debug build succeeded with two NuGet vulnerability-data warnings (nuget.org unavailable); server tests 14 passed; server typecheck passed. Mac was not built. Source inspection: `macos/Sources/CoupleCore/Client.swift:654` ignores unknown frame types; `macos/Sources/CoupleCore/Frames.swift:40` accepts extra fields and handlers at `Client.swift:582` and `:606` do not use profile.

Stage 3 follow-up: guarded first completion and skip sends; documented reconnect delivery of later edits. Added two relay client tests for exchange, later edits, offline delivery, restart, held-message ordering and overrides. These integration tests were skipped because LITTLEHEARTS_TEST_RELAY was not set. No dedicated old-relay unit test was written (see the final check). `dotnet test windows/LittleHearts.Core.Tests --no-restore`: 50 passed, 10 skipped, 0 failed; NuGet vulnerability metadata was unavailable.

Final check (Claude): against a local relay with this change, 60/60 Core tests passed. Against the relay from `dev` (no capability flag), only the two new profile tests failed and all 58 others passed, so the new app keeps working on the old relay. A long gap between the two About you completions is covered by the stored profile (offline test); no separate timed test.
