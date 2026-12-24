# Brief: show the partner's name and avatar before the first message

Read `CLAUDE.md` and `shared/protocol.md` first. Work only in this folder. Do not commit, push, deploy or use screen control. Do not edit `macos/` or `mockup/`.

## Cause
Name and avatar travel only inside messages. Until the partner sends one, the app shows "Partner" and the default avatar.

## Design (follow it; say so if something cannot work)

**New `profile` frame**, separate from messages so it can never replace a held message.

- App to relay: `{"type":"profile","box":B}`. Relay to app: the same shape.
- Accepted only on a linked socket. Same box checks as `send`. No reply to the sender.
- Relay keeps one profile box per recipient in its own table (`profiles`), replacing the older one. It forwards at once if the partner is connected. It sends the stored one on every `hello`, after `ready` and before any held message. No ack. It is deleted wherever messages are deleted (unlink, stale link removal). It is never logged.
- Relay adds `"profile":true` to `ready` and to `pair.done`.

**Apps**
- Send `profile` only if the current connection's `ready` or `pair.done` had `"profile":true` (an older relay would answer `bad_request`). Forget the flag on disconnect.
- Send it (a) on every `ready` once About you is completed or skipped, and (b) right when About you is completed or skipped, if paired and online. Nothing else sends it: later changes still travel with the next message. No new saved "pending" state.
- Never send it while unlinking or cancelling.
- Seal: same key, `nonce || ciphertext || tag`, `aad = "couple-profile-v1" || sender public key`. Plaintext JSON `{"sentAt":ms,"avatar":"...","name":"..."}`. `avatar` and `name` follow the message rules (same omission, `""` and validity rules; same source as `SendMessageAsync`, including the DEBUG test-name fallback).
- Receive (paired only): decrypt; drop silently on any failure. Save one new value `PartnerProfileAt` (sender's `sentAt`). Apply name/avatar only if `sentAt >= PartnerProfileAt`. A message applies its name/avatar by the same rule and then sets `PartnerProfileAt`; its text is still shown under the existing rules even if its profile fields are too old. Never touch the receiver's local nickname/avatar override, the shown message, or notifications. Cleared on unlink/reset like the other partner fields.
- A send failure on this frame must not mark the last message as failed or held.

## Files
- `shared/protocol.md`: document the frame, capability flag, sealing, when to send, and the `sentAt` rule, clearly enough that the Mac app can be written from it alone. Replace the statements that say name/avatar only arrive with messages.
- `shared/testvectors.json` and `server/scripts/make-vectors.mjs`: add a profile vector (do not change existing vectors' values).
- `server/src`, `server/test`: the relay part, with tests: stored and delivered to an offline partner, delivered again after reconnect, held message not replaced, removed on unlink, rejected before linking, capability flag present.
- `windows/LittleHearts.Core` and its tests: the app part, with tests including: partner offline when the other finishes setup; old relay (no flag) sends nothing; older held message does not undo a newer profile; local override wins; vector passes.

## Also check (read only)
From `macos/` code, confirm a current Mac build ignores an unknown `profile` frame and an extra `profile` field in `ready`/`pair.done`. State the file and line.

## Verify
Run the server tests and typecheck (`server/`, npm), `dotnet test windows/LittleHearts.Core.Tests`, and `dotnet build windows/LittleHearts/LittleHearts.csproj -c Debug`. If something cannot run in the sandbox, say which and why.

## Report
Write `docs/briefs/profile-sync-report.md`: what changed by file, test results with counts, anything that differs from this brief. Short.
