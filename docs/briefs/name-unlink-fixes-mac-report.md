# Name and unlink fixes — macOS

## Changes

- About you now starts with the computer account default and the bundled Little Hearts avatar each time a new pairing reaches the screen.
- Continue and own-profile Save are disabled for blank names; blank drafts are not submitted. Skip uses the displayed account default.
- Local unlink, partner unlink, and unfinished pairing reset clear profile data, recent emoji, messages, pairing codes, cached view-model drafts, traces, and legacy keychain data.
- Theme and auto-clear preferences survive resets; other app preferences remain outside the cleared client state.
- Added coverage for blank names, immediate unlink cleanup, delayed partner unlink after restart, and unfinished pairing reset.

## Verification

- `swift build --disable-sandbox --package-path macos` — passed.
- `swift test --disable-sandbox --package-path macos` — 81 tests, 0 failures, 8 skipped. All 5 local data cleanup tests passed.
- The 6 relay integration tests were skipped: the wrapper lacks `server/node_modules/wrangler`, and global Wrangler could not bind to loopback in the sandbox. No hosted relay was used.
- The 2 cross-platform tests require `.github/scripts/cross-platform.sh` and were skipped.
- App UI behavior was compile-checked, not manually exercised.
- Review follow-up: profile writes now require a paired, non-unlinking client; the open Settings editor closes when pairing ends.
- Draft clearing is edge-triggered when unlink starts, preserving code typed while unlink delivery is pending; reset with no role still persists a full pair-data wipe.
- Current verification attempt: requested `swift test --disable-sandbox --package-path macos` did not start; Swift could not write its module cache under `/Users/neel/.cache/clang` (Operation not permitted).
