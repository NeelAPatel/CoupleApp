# Brief: Little Hearts Mac UI and naming

`docs/briefs/mac-core.md` is the full scope. `CoupleCore` is built and its tests pass, including a two-client run on the local relay. Do not change its behaviour except where named here; report bugs you find.

## 1. Name the app Little Hearts
- Display name `Little Hearts`; package `LittleHearts`; targets `LittleHeartsCore`, `LittleHearts`, `LittleHeartsCoreTests`.
- Bundle identifier `io.github.neelapatel.littlehearts`. Use it as the Keychain service prefix and in the storage folder name.
- Keep the protocol strings `couple-msg-v1` and `couple-check-v1` exactly as they are.
- Env variables stay `COUPLE_RELAY`, `COUPLE_PROFILE`, `COUPLE_RELAY_TEST`.

## 2. Default relay
`wss://littlehearts-relay.neobuilds.workers.dev/ws` (see `shared/protocol.md`), overridden by `COUPLE_RELAY`. Tests must never connect to it. A close code of 1006 after the app closes its own connection is a normal disconnect.

## 3. AppKit UI
Replace the placeholder `main.swift`. The look: the Mac parts of `mockup/` (`index.html`, `css/native.css`, `js/native.js`). Native AppKit controls, Apple's Human Interface Guidelines, no web views.
- Menu bar item: circle partner avatar and message text (about 30 characters, then truncate).
- Dropdown (popover or menu): avatar spanning two rows, message, timestamp, Send and Clear. Compose field with a 150-character counter.
- Pairing screens: create code (show, copy, refresh, auto refresh on expiry), enter code, compare 4 emoji, confirm or cancel.
- States: server offline, "Update needed", "Code not valid", "Server is full", sending (pending).
- Partner avatar picker (mockup's set), Unlink with two-step confirmation saying it can't be undone and you would have to pair again, Quit.
- Standard Cut/Copy/Paste/Select All must work in the text fields.
- Not in this step: notifications, presence, auto-clear, animation, heart badge, start at login, update check.

## 4. Build script
`macos/build-app.sh` builds an ad-hoc signed `macos/dist/Little Hearts.app` (`LSUIElement`, local networking allowed for `ws://127.0.0.1`).

## Done
Tests pass and `bash macos/build-app.sh` produces the app. Sandbox test command:
`CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos`
Do not commit. Report in under 25 lines: what was built, what was run, what is unverified.
