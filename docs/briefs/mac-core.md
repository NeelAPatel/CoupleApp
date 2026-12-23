# Brief: Mac app core

Build the core of the Mac app in `macos/`. Swift + AppKit, no web views, no third-party packages.

## Read first
- `CLAUDE.md`, `docs/plan.md`
- `shared/protocol.md` (the contract, do not change it or anything in `shared/` or `server/`; report any problem instead)
- `shared/testvectors.json`
- The approved look: the Mac parts of `mockup/` (`index.html`, `css/native.css`, `js/native.js`). Mockup code is throwaway, do not port it.
- `server/src/` if the relay's behaviour is unclear.

## Layout
A Swift package (`macos/Package.swift`), deployment target macOS 14:
- `CoupleCore` library: crypto, message format, relay client and app state. No AppKit. Storage and clock are injectable.
- `CoupleApp` executable: AppKit UI only.
- Tests for `CoupleCore`.
- `macos/build-app.sh`: builds an ad-hoc signed `macos/dist/CoupleApp.app` (menu bar only, `LSUIElement`, allows `ws://127.0.0.1`).

## Scope
- Menu bar item: circle avatar and message text (about 30 characters fit, truncate after).
- Dropdown: avatar spanning two rows, message, timestamp, Send and Clear. Send box counts to 150 characters.
- Pairing: create code (show, copy, manual refresh, auto refresh on expiry, watch `expiresAt`), enter code, compare 4 emoji, confirm or cancel. B checks the commitment.
- Send (pending until `sent`, resend after reconnect), receive, `ack`, dedupe by id, drop stale or invalid, clear.
- Auto-clear (never, 1, 8, 24 hours) may be left out; it is a later step. So are notifications, presence dots, animation, heart badge, start at login, update check.
- "Server offline" and "Update needed" states, and the error codes in the protocol.
- Unlink with the two-step confirmation, including offline unlink as the protocol describes.
- Reconnect after restart, keepalive, backoff, close code 4000.
- Pick the partner's avatar (the mockup's set).
- Secrets in Keychain. Latest message and pending send survive a restart. Never log message text, keys or tokens.
- Follow Apple's Human Interface Guidelines. In-app text short.

## Configuration for testing
- Relay URL from env `COUPLE_RELAY`, default `ws://127.0.0.1:8787/ws` (nothing is deployed yet).
- Env `COUPLE_PROFILE` separates storage (Keychain and files), so two copies can pair with each other on one Mac.

## Tests (required)
- Every entry in `testvectors.json`.
- State logic with a fake transport: pairing both roles, commitment mismatch, dedupe, stale message, resend, offline unlink.
- One integration test, run only when `COUPLE_RELAY_TEST=ws://...` is set: two real clients pair, exchange messages both ways, deliver a held message to an offline partner, restart from stored state, unlink. Use in-memory or temporary storage, not the real Keychain.

## Done
`swift build` and `swift test` pass. In your sandbox use `swift build --disable-sandbox` and keep caches inside the workspace (`--cache-path`, `CLANG_MODULE_CACHE_PATH`) if needed. You have no network, so Claude runs the integration test. Do not commit.

## Report
At the end, list what you built, what you ran with results, and what is missing or unverified, in under 30 lines.
