# Pairing screens and Start over (Mac)

- Files: `AppDelegate.swift`, `AppModel.swift`, `NotificationService.swift`, `PairingViews.swift`, `Client.swift`, `Storage.swift`, `ClientTests.swift`, `StorageTests.swift`, `build-app.sh`, new `run-test.sh`, and `.gitignore` under `macos/`.
- Removed Settings from the first screen; the menu bar menu, app menu (`⌘,`), and paired screen still open Settings. Added the disabled Server control and Confirm Pair Start over flow. Closing an active pairing panel also cancels the attempt.
- Start over now persists a profile scoped Keychain cancel token after confirmation, reconnects to unlink, and clears it after `unlinked`. Both pairing roles retain confirmation credentials across restart. Added coverage for cancel before confirm, after one confirmation, after both confirmations, and while offline, including an offline partner reconnecting.
- Separation checked: profile components feed Keychain services, state and log folders, UserDefaults suffixes, notification identifiers, and notification attachment folders. Sanitized profile names retain a hash to avoid collisions. Shared system settings are notification authorization, login item registration, and Settings window position; none contain pairing, name, or message data.
- Verification: `swift test` — 33 tests, 0 failures, 1 relay integration test skipped; `LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh` succeeded. `actool` printed unavailable CoreSimulator diagnostics but exited successfully. The runner’s `open` arguments were checked from another working directory with a stub.
- Left undone: relay integration needs a local endpoint via `COUPLE_RELAY_TEST`; none was configured.

## Claude check (after Codex)
- Removed an unasked change that cancelled pairing whenever the panel closed (it would kill the code while the user went to send it).
- Server button: now icon-only and dimmed. Back from "Code not valid" or a failed attempt clears the error again.
- `swift test` with a local relay: 33 tests, 0 failures, none skipped. Server: 13 passed.
- Two app copies against a local relay: first screen, Create code, Enter code, Confirm pair, Start over after confirming; both returned to the first screen. Server button reads disabled with the right help tag and label through accessibility; the hover pop-up itself was not seen.
