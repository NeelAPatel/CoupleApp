# Brief: pairing screens and Start over (Windows + relay)

Work only in this folder (branch `pairs-screens`). Do not touch `macos/`, do not commit, do not push, do not deploy the relay. Print at most 150 lines per command. Use stock WinUI controls, minimal changes, match the surrounding style.

Read `shared/protocol.md`, section Pairing (the "Start over" rules are new and are the contract).

## Changes
1. First screen (`windows/LittleHearts/Views/UnpairedView.xaml[.cs]`): remove the Settings button and its now-unused wiring.
2. Create code screen (`Views/PairingView.xaml`): after the Refresh button add a thin vertical separator (stock, theme brush), then a Server button (same subtle icon-button style, FluentIcons `Server`), always disabled. Tooltip and `AutomationProperties.Name` are exactly `Server selection (disabled | coming soon)`. A disabled WinUI control shows no tooltip, so put the tooltip on an enabled wrapper with a transparent background, as Microsoft recommends.
3. Confirm Pair (`ConfirmPairView` in `Pages/PanelPages.cs`): add a `Start over` button at the left of the action row (main button stays on the right). It stays enabled after Confirm. It calls `CoupleClient.CancelAsync`.
4. `LittleHearts.Core`: make `CancelAsync` follow the protocol's Start over rules, including offline and already-confirmed cases, with a persisted cancel token that survives restart, `Reset`, `CreateAsync`/`JoinAsync` (keep Create code and Enter code disabled while it is saved). Check also: any other path where one side cancels or unlinks during pairing and the other stays on the confirm screen. First try to reproduce that report with two real clients against a local relay and say what you found.
5. `server/src/relay.ts`: on `hello` with no link, end a pending pairing that holds that token (other side gets `pair.failed` `cancelled`), then answer `unlinked`.
6. Test name: in DEBUG builds only, if the environment variable `LITTLEHEARTS_TEST_NAME` is set and no own name is saved, send it as the sender name (and prefill it in the name field if that is trivial). Release builds must ignore it.

## Tests
- Add server tests (vitest) for the new hello rule, and Core tests for: Start over before confirm, after confirm while partner not confirmed, after both confirmed, and while offline. Partner ends on the first screen each time, including a partner that was offline and reconnects.
- Run the server tests, then all .NET tests including relay integration tests against a local relay (`npx wrangler dev` on 127.0.0.1:8787, `LITTLEHEARTS_TEST_RELAY=ws://127.0.0.1:8787/ws`). Stop only the processes you start.
- Build the app: Debug x64.

## Report
Write `docs/briefs/pairs-screens-report.md` (short): files changed, what reproduced, test counts, the built exe path, anything left undone.

## Stage 2 (current)
Items 1, 2 and 5 are done. The first run stopped early: there is no blocker, so finish everything below before writing the report.
- Item 4 in `CoupleClient.cs` / `Storage.cs` (cancel token), then item 3 (Start over button), then item 6.
- Then the tests, the local relay integration run and the Debug x64 build. If something fails, fix it; if you truly cannot, write the exact error in the report.
