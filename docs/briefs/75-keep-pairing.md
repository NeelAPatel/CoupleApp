# 75 · Uninstall offers "Keep pairing" only when paired (Windows)

Read AGENTS.md, CLAUDE.md, docs/plan.md first. You are in a git worktree; do not commit or push. Smallest change possible; another task is editing app identity in the same installer, so touch only what this needs.

## Do
The uninstaller shows the "Keep pairing" choice only when a pairing actually exists. With no pairing, do not ask; uninstall cleans up as it does today when not keeping. If it cannot tell (unreadable or locked data), treat it as paired so nothing is lost. Check how silent uninstall behaves and do not change it. Prefer Inno Setup's documented features. Add tests for the detection where the code allows.

## Safety
Never install, uninstall, run, stop, or read the data of the "Little Hearts" app installed on this PC. Do not run any installer or uninstaller. Never contact the live relay.

## Also report, without changing it
Can unreadable or corrupt saved data still wipe the pairing (finding 2 of the update audit, see docs/briefs and git log)? Say yes/no with file:line and the path by which it happens.

## Check
Run the Windows unit tests, compile the installer if possible without installing, then `.github/scripts/format.sh windows`.

## Report
Write `docs/briefs/75-keep-pairing-report.md`: files changed, exact test results, what is untested, the finding 2 answer.
