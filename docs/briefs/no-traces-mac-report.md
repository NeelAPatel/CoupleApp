# No traces on Mac

| Scenario | Before | After |
|---|---|---|
| Unlink | Keys and messages were cleared; logs, debug traces and notification images could remain. | Pair state, secrets, logs, debug files and cached notification faces are cleared. An offline unlink retains its relay token and pending flag until acknowledged. Own settings and name remain. |
| Partner unlinks | Pair state was cleared on receipt. | Cleanup also runs when the partner's unlink arrives, including after reconnect. |
| Restart, sleep, network loss or update | Restart before About you finished could cancel a completed pair. | A pair confirmed by `pair.done` survives restart and About you remains incomplete; an interrupted confirmation still cancels. Existing unreadable files are retried and then cause startup to fail without overwriting. |
| Uninstall | Dragging the app to Trash left local data and the relay pairing. | Settings offers an uninstall confirmation, attempts relay unlink for five seconds, removes local app data and requests that macOS move the app to Trash. An offline relay pairing can remain until relay expiry. |
| Trial | Development and release bundles shared a bundle ID. | Trial uses its own bundle ID, support directory and login and notification identities; release and trial flags cannot be combined. |

Dragging the app to Trash alone still leaves pairing data, preferences, caches, notifications and login registration. macOS may retain system records such as crash reports, backups and notification or login service records; the app cannot erase system-owned history. Relay provider logs and backups follow the provider's retention policy.

Added XCTest coverage for trace cleanup, both unlinking clients, exact uninstall paths and look-alike neighbors, a fake legacy Keychain eraser, unreadable stores, restart and live quit before About you completes, and cleanup retry after failure. Existing client tests cover offline unlink, reconnect and older saved credentials. Focused client and cleanup tests: 41 passed, zero skipped. The required build passed with `CLANG_MODULE_CACHE_PATH` redirected to `/private/tmp/no-traces-clang`. The earlier trial package build passed and its generated bundle ID was checked; its generated bundle was removed from the worktree. Trial signing now follows normal development signing, which was not rerun because it would query the real Keychain. SwiftPM and Xcode reported sandbox-denied user cache and simulator log access.

Unpaired startup retries trace and legacy Keychain cleanup, including while unlink is pending. Legacy cleanup enumerates matching services for all profiles, excluding trial services; trial uses a null eraser. Uninstall clears preferences after recycling and exits without normal application termination; it also removes exact binary cookie and ByHost preference paths. Notification center configuration precedes the first model snapshot.

Checked afterwards, outside the sandbox with a local relay: all 77 Mac tests passed, 0 skipped (75, plus 2 Mac-Windows), with dev af84bd6 merged in. Not verified: actual notification removal, login registration, Keychain cleanup, Trash and the uninstall screen (Codex computer use was refused on the trial app). Cleanup can still fail if access remains unavailable; it is retried on the next unpaired startup.

The relay integration matrix now expects both clients to remain paired after quit or crash following `pair.done`, and checks reconnection and incomplete About you after restart. Explicit cancel and quits before `pair.done` retain their reset expectations. The updated test passed against a local relay.
