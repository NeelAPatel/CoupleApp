# Brief: Mac side of profile synchronization

Read `CLAUDE.md`, `shared/protocol.md` (section "Profile synchronization", plus the sender avatar and name rules) and `shared/testvectors.json` (`profile`) first. Work only in this folder, only under `macos/` and `docs/briefs/`. Do not commit, push, deploy or merge. Do not use screen control and do not start or quit the app.

## Task
The partner's name and avatar must reach both sides as soon as either finishes About you (or skips it), before any message, including when one side is offline or restarts then. Windows and the relay are done (commit 4da6802; see `windows/LittleHearts.Core/CoupleClient.cs`, `Crypto.cs`, `Storage.cs` and `docs/briefs/profile-sync.md` for behaviour). Implement the Mac app part to match the protocol document.

Required:
- Read `"profile":true` from `ready` and `pair.done`; remember it for the current connection only. Never send `profile` without it.
- Send `profile` on every `ready` once About you is completed or skipped, and right when it is completed or skipped while paired and online. Not on later edits. Never while unlinking or cancelling.
- Seal and open with `aad = "couple-profile-v1" || sender public key`. Same avatar/name omission and validity rules and same source as messages (including any test-name fallback).
- Receive (paired only): drop invalid or undecryptable ones silently. Persist `PartnerProfileAt`; apply name/avatar only if `sentAt >= PartnerProfileAt`. Messages follow the same rule for their name/avatar, but their text is still shown under the existing rules.
- Local partner nickname/avatar overrides win and are never changed. A profile never replaces, hides or clears a message, never notifies, never animates, and a failed profile send never marks a message failed.
- Clear `PartnerProfileAt` with the other partner data on unlink and reset. Old saved data without the field must still load.
- The UI must update when a profile arrives while the panel or Settings is open.

Keep it small. No unrelated changes.

## Tests
Add tests under `macos/Tests/CoupleCoreTests` for: the profile test vector; partner offline when the other finishes setup; restart before delivery; relay without the flag gets no profile; older held message does not undo a newer profile; local override wins; unlink clears the timestamp. See `IntegrationTests.swift` for how a local relay is used (`server/`, npm; `ws://127.0.0.1:8787/ws`).

Run `swift test` in `macos/` (use `--disable-sandbox` and cache/build paths under `macos/.cache`, as `build-app.sh` does) and a release build. If a local relay cannot run in the sandbox, say so.

For protocol compatibility with Windows: if `dotnet` is available, say what could be checked; otherwise the shared vector is the check.

## Report
Write `docs/briefs/profile-sync-mac-report.md`: changes by file, test results with counts, anything that differs from the protocol document or could not be run. Short.
