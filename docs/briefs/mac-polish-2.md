# Brief: Mac polish batch 2 (your name and avatar)

Read `docs/ui-polish-plan.md` (batch 2), `shared/protocol.md` ("Sender avatar", "Sender name") and `shared/testvectors.json`. Change only `macos/`. Use stock SwiftUI first. Do not commit.

Core (`macos/Sources/CoupleCore`):
- `MessageContent` gains optional `name`, validated exactly as the protocol says; a bad or missing name never drops the message. Add tests that reproduce the new test vectors.
- Save the partner's last valid sent name and avatar with the pairing; delete on unlink. Save our own name and send it (and our avatar) with every message.
- Local changes to the partner's name and avatar are stored separately as optional overrides, never sent. Shown name = override, else sent name, else `Partner`. Shown avatar = override, else sent avatar, else blank. Old saved defaults ("Partner", "🐻", "heart") count as unset; old stored data must still load.

UI (`macos/Sources/CoupleApp`):
- After pairing: screen `About you`, subtitle `Your partner sees this with your next message.`, large own avatar (at least 72 pt) with the overlaid pencil (reuse `AvatarButton`'s look) opening the emoji picker, name field hint `Your name` (24 characters at most), `Skip` left, `Continue` right.
- `Edit partner`: subtitle `Only you see this.`, avatar with pencil opening the same emoji picker for the partner override, name hint `Your partner's name`, button `Use their name and avatar` (clears both overrides), `Cancel` left, `Save` right. Cancel discards an avatar picked there.
- Settings: a `You` section with own avatar with pencil and name field.
- Emoji picker: one picker for both targets, larger preview of the selection; Back/Cancel returns to the screen that opened it, without losing a typed name.
- A blank avatar is an empty circle (main view, message rows, edit screen). In the menu bar, a blank avatar shows no emoji (keep the existing icon-only behaviour sensible).

Run `swift build` and `swift test` with `--disable-sandbox` and `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Never use the live relay.

Write `docs/briefs/mac-polish-2-report.md`: a short table of changes (file:line), test results, what you could not check.
