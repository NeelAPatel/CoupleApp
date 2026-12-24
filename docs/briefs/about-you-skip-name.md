# Brief: Skip uses a default name (About you)

Neel's words: "Skip = use hostname of machine. While we're in worktree, use OS@<worktree> when skipping since it will use default values. On the bottom left of that screen, both OS's show that skip will use <default name>."

This run is the Mac side only (`macos/`). Do not touch `windows/`, `server/` or `shared/`. Do not commit, switch branch or push. Keep the change small.

1. Skip on About you (`NamePartnerView`, `AppModel.saveProfile(skip:)`) saves a default name instead of no name, and ignores whatever is half typed (name and avatar).
   - Build made from a worktree: `Mac@<worktree name>`. Reuse the existing detection behind the Quit label (`TrayBuildLabelSuffix`, written by build-app.sh as ` (worktree: NAME)`); a branch-only suffix such as ` (dev)` is not a worktree.
   - Otherwise: the machine's hostname, first label only (no `.local`).
   - Fit the existing name rules (`MessageContent.normalizedName`, 24-character limit) so it is never rejected.
   - If a name is already saved, Skip keeps it (never overwrite a chosen name).
2. Bottom left of About you, on the button row: "Skip will use <that name>", secondary caption. A long name truncates on one line and must not push or shrink the buttons. Help tag with the full text.

Add a cheap test for the default-name rule if it can live in CoupleCore. `swift test` in `macos/` and `LITTLEHEARTS_TEST_BUILD=1 sh macos/build-app.sh` must pass. Report what you verified and what you could not.

## Windows (not this run)
Same behaviour: `Windows@<worktree name>` for worktree builds, otherwise the machine name, and the same line at the bottom left of About you.

## Mac follow-up

None identified by source inspection for this unlink and re-pair issue: unlink clears pairing credentials and state, and the app resets its confirmation indicator. Verify the complete cross-platform flow by hand.
