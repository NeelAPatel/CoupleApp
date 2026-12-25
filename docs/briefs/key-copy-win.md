# Brief: saved key copy (Windows), 1.0.3 follow-up

Problem: if `%LOCALAPPDATA%\LittleHearts\default\state.dat` is damaged or missing, the app starts unpaired with no warning, the next save overwrites the file, and the partner stays linked to a dead device. Fix: keep a second copy of the identity on the same computer and restore from it.

Only touch `windows/`, the Windows lines of `README.md` and `docs/plan.md`. No relay or message format change. Keep it small.

## Spec

- File `keys.dat` next to `state.dat`, DPAPI CurrentUser like `state.dat`, written atomically. It holds only: PrivateKey, PublicKey, PartnerKey, Token, SupportId, Creator, Confirmed.
- Write it when pairing completes or any of those values change, and on first launch of an existing confirmed pairing that has no copy. Do not rewrite it on every save when nothing changed. Never write it for an unconfirmed or half-finished pairing, or while an unlink is pending.
- On load: if `state.dat` is unreadable (decrypt or parse failure, not a JSON object) or missing, and `keys.dat` is good (all of PrivateKey, PublicKey, PartnerKey, Token present and Confirmed), restore those values into fresh data and stay linked. Other data starts fresh. The partner profile comes back from the server.
- A `state.dat` that parses but has lost the keys or token to per-property errors counts as unreadable.
- Before a save can overwrite an unreadable `state.dat` or `keys.dat`, rename it to `<name>.bad` (replace an older `.bad`).
- A locked file or permission error must never restore, rename or discard anything: keep the current behaviour (retry, then throw). This applies to both files.
- Both bad or missing: start unpaired.
- Unlink, reset, and server-reported `unlinked` delete `keys.dat` and any `*.bad` FIRST, before saving the unlinked state, so a crash in between can never bring back an old pairing.
- A failure to write the copy must not break pairing or messaging; log it.
- Log one line (no secrets, no names) when state is restored from the copy.
- Uninstall with "Keep pairing" unchecked erases everything, including `keys.dat` and `*.bad`. Checked keeps `state.dat` (trimmed, as now) and `keys.dat`, and deletes `*.bad`. When the trimmed data is not linked, `keys.dat` must not survive. If `state.dat` is damaged but `keys.dat` is good, a checked uninstall must keep the pairing.
- The installer dialog's "Files left" text and the README's Windows uninstall line list `keys.dat` too.
- `docs/plan.md`: replace "No key backup or recovery" with one short line that describes this local copy (no recovery for a new or lost computer).

## Tests

Add to `LittleHearts.Core.Tests`: restore from damaged and from missing `state.dat`; `.bad` rename; locked file leaves everything as is; both bad starts unpaired; unlink and server `unlinked` delete copy and `.bad`; existing pairing gets a copy on first launch; both uninstall choices. Update existing tests that expect only `state.dat` to remain.

Run `dotnet test windows/LittleHearts.Core.Tests` if the sandbox allows, and `dotnet format` only on the files you changed (do not reformat whole files that were already unformatted).

## Report

Write `docs/briefs/key-copy-win-report.md`: what changed, test results, anything not done. Under 25 lines. Do not commit.
