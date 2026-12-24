# Brief: Windows, Skip uses a default name (About you)

Windows side of `docs/briefs/about-you-skip-name.md`. Change `windows/` only, plus your report. Do not touch `macos/`, `server/`, `shared/`. Do not commit, switch branch, merge or push. Keep the change small, built-in WinUI controls only.

1. Skip on About you saves a default name, ignoring a half-typed name or new avatar. A name already saved is kept.
   - Worktree build: `Win@<worktree name>`. Reuse the detection behind the Quit label (`TrayQuitLabelSuffix` assembly metadata, ` (worktree: NAME)`); a branch-only suffix such as ` (dev)` is not a worktree.
   - Otherwise: the PC's hostname (first label only).
   - Match the Mac rule in `macos/Sources/CoupleCore/Messages.swift` `defaultName`: drop control characters, cut to 24 characters by grapheme (and 200 UTF-8 bytes), then normalize; fall back to `Windows` if empty. It must never be rejected by `Crypto.NormalizeName`; check how that counts length.
2. Bottom left of About you, on the button row: `Skip will use <that name>` (or the saved name, if one is saved), caption style, one line, trimmed with ellipsis, tooltip with the full text. It must not push or shrink the buttons.
3. Put the name rule in `LittleHearts.Core` with a cheap test, and test that skip saves it and keeps a saved name.

`run-test.ps1` must still start unlinked. Core tests pass and the app builds. If the screen is reachable without pairing, launch your test build, click Skip and check; close only processes you started. Write `docs/briefs/about-you-skip-name-win-report.md`, short: what changed, what you verified, what you could not. No personal details or local user paths.
