# Brief: pairing screens and Start over (Mac)

Work only in this folder (branch `pairs-screens`). Change only `macos/` and the report file. Do not commit, push or deploy. Print at most 150 lines per command. Native SwiftUI, system styling first (Apple HIG), minimal changes, match the surrounding style.

Read `shared/protocol.md`, section Pairing (the "Start over" rules are the contract). The Windows side is finished in commit 4c25f9a (`git show 4c25f9a -- windows`): mirror its behaviour, in `windows/LittleHearts.Core/CoupleClient.cs` especially.

## Changes
1. First screen: remove the Settings button and its unused wiring. Do not remove other ways to open Settings (menu bar item's menu, app menu / Cmd+,); confirm in the report that they exist.
2. Create code screen: after Refresh add a vertical separator (`Divider`), then a Server button (SF Symbol, same style as Refresh), always disabled. Help tag and accessibility label are exactly `Server selection (disabled | coming soon)`. The help tag must still appear although the button is disabled: if `.help` on a disabled control does not show, put `.help` on an enabled container around it.
3. Confirm Pair: add a `Start over` button at the left of the action row (main button stays right). It stays enabled after the user has confirmed. It calls the client's cancel.
4. `CoupleCore` (`Client.swift`, `Storage.swift`): follow the protocol's Start over rules, including offline and already-confirmed cases, with a cancel token saved in the Keychain-backed storage like the other secrets, surviving restart, reset and unlink. Create code and Enter code stay disabled while it is saved. Check every path where either side cancels or unlinks during pairing: both must end on the first screen, also an offline side on reconnect.
5. Test builds. `macos/build-app.sh`: default behaviour unchanged (release). With `LITTLEHEARTS_TEST_BUILD=1`: build the debug configuration into `macos/dist-test/Little Hearts.app` and write a new unique build id (timestamp) to `macos/dist-test/build-id`. Add `macos/run-test.sh`: it launches that app with `open -n --env`, setting `COUPLE_PROFILE=pairs-screens-<build id>` and `LITTLEHEARTS_TEST_NAME=Mac@pairs-screens`; it must not rebuild, must work from any current folder, and must fail with a short message if there is no build. So each new build starts unlinked with no saved pairing, and relaunching the same build keeps its pairing. No relay override (live relay). Keep `dist-test` out of git.
6. In DEBUG builds only, if `LITTLEHEARTS_TEST_NAME` is set and no own name is saved, send it as the sender name (prefill the name field if trivial). Release must ignore it.
7. Verify that everything saved is separated by `COUPLE_PROFILE` (Keychain items, data files, UserDefaults keys, logs, notifications). Fix anything shared that could carry pairing, names or messages into a new profile; list in the report anything left shared.

## Tests
- Core tests for: Start over before confirm, after confirm while partner has not confirmed, after both confirmed, and while offline (cancel token persisted, unlink on reconnect). Partner ends on the first screen each time, including an offline partner that reconnects.
- Run `swift test` (use `--disable-sandbox` and the cache paths from build-app.sh), then `LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh`. Relay integration tests need a local relay; skip them if your sandbox blocks the network and say so.

## Report
Write `docs/briefs/pairs-screens-mac-report.md` (short): files changed, how separation was checked, test counts, anything left undone.
