# Blank names and a full wipe on unlink (ships as 1.0.2)

This branch is dev plus the 1.0.2 cleanup. Both must keep working. Do the platform you were asked for only (macos/ or windows/). Do not change the message format or server/. Keep the change small; no new features.

"Account name" = the existing default from the computer account (DefaultName / defaultName).

1. About you: Continue is disabled while the trimmed name is empty. No fallback name is saved for a blank field.
2. Settings, your own profile: Save is disabled while the trimmed name is empty.
3. About you is always filled fresh each time it appears: account name and the default Little Hearts avatar on a new pairing. No leftover text or emoji from a cached view or saved draft.
4. Skip saves the account name, and the "Skip will use …" text shows the account name.
5. Unlink wipes both sides as if never used. This covers: unlinking here, the partner unlinking (also when received later, after being offline or a restart), and an unfinished pairing being reset. Wipe own name, own avatar, recently used emoji, partner nickname/emoji and received name/avatar, messages, and any pairing code shown or typed in a code box (cached pages and view-model drafts too).
6. Keep app settings: theme, auto-clear, notifications, privacy switches, start at login, animations, background.

Tests: add tests for 1–5 where the code is testable, update tests that expect the old blank-name fallback, and run the whole suite for your platform, including the 1.0.2 cleanup tests. Do not weaken or delete a 1.0.2 test. Relay tests may run against a local `wrangler dev` (see .github/scripts/with-local-relay.sh), never the live relay.

Report in docs/briefs/name-unlink-fixes-<mac|win>-report.md, under 40 lines: what changed, test counts, anything not done or not verified. Do not commit.
