# Brief: part 2 of sabotage-test-win.md (same rules and environment)

Your first pass (sabotage-test-win-report.md) left required areas untested. Keep the tests you added. Now do these breaks one at a time, restoring each, mostly in windows/LittleHearts.Core (the client) plus server validation:
1. Encryption: client sends plaintext; client accepts plaintext; wrong/static key accepted; key derived without the partner's key; nonce reused/constant; authentication tag check removed or decrypt failure ignored and the message still shown; server accepts a non-box/plaintext payload.
2. Pairing on the client: emoji confirmation skipped (link completes without the user confirming), or emoji not derived from both keys.
3. Unlink on the client: local keys/link data/messages not deleted on unlink or on the partner's unlink.
4. Wrong recipient on the client: message from a previous link accepted.
5. Saved data surviving an update: change a saved JSON field name or format in Core storage/preferences; change DpapiStorage (entropy, scope or file format). Try linking windows/LittleHearts/DpapiStorage.cs into a test project (as Avatar.Tests does with AvatarEmoji) and pin today's on-disk format with a blob/fixture or literal names. The state file name in App.xaml.cs may stay reported as untestable unless it can be tested without product changes.

For each miss: add a test, prove it fails with the break and passes without. Finish with all suites passing, no skips, and only test files changed. Rewrite sabotage-test-win-report.md as ONE combined table covering both passes (columns: break | file | caught before new tests yes/no | test name, Server or Windows), baseline and final counts, new tests, and what cannot be tested here. Do not commit.
