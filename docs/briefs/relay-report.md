# Relay report (checked by Claude, 22 December 2026)

Built by Codex (`gpt-6.1-terra`, medium). Its first run wrote no code; the second built the relay and tests.

- Relay: one SQLite Durable Object, hibernating WebSockets, hashed tokens, one held message per recipient, request logs off.
- `npm test`: 8 passed (2 files). `npm run typecheck`: passed.
- Vectors also reproduced on Windows with .NET (`ECDiffieHellman`, `HKDF`, `AesGcm`, `StringInfo`). **Not yet checked on Mac with CryptoKit.**
- Claude fixed after the run: test packages (the pool package did not support Vitest 5 and is renamed), and the emoji list (64 near-identical faces replaced with distinct pictures).
- Not deployed. Emoji rendering on Windows 10 not checked by eye.
- Expired pairings are cleared on the next message, so a waiting app should also watch `expiresAt`.

- Implemented six-character pairing codes and retained B's entered code as the support ID in completed links and ready responses.
- Added a startup-safe SQLite column upgrade, privacy-limited relay event logging, and Wrangler observability settings with invocation logs and traces disabled.
- Updated protocol and privacy docs; added coverage for support ID delivery, schema upgrade, and the log field allowlist.
