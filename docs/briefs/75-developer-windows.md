# 75 · Developer identity (Windows, shared, CI)

Read AGENTS.md, CLAUDE.md, docs/plan.md, docs/conventions.md first. You are in a git worktree; do not commit or push. Keep the change small.

## Shared spec (the Mac half follows the same)
- Only the CI build from `main` is "Little Hearts". It keeps every current identifier exactly, so public 1.0.3 upgrades in place with its pairing.
- Every other build (local, any branch, `trial/`, test installers) defaults to "Little Hearts Developer", with its own value for every one of: app/display name, installer AppId, install folder, exe name (the uninstaller kills by image name), data root, mutex and event names, login entry, notification IDs, uninstall entry and cleanup, WidBar or other integration names, and the relay (the test relay).
- Public identity needs an explicit opt-in that only `release.yml` on `main` sets. The live relay goes with that opt-in, and only with it.

## Do
1. Find every identifier and relay URL (app, Core, installer .iss, build-installer.ps1, widbar, run-test.ps1, scripts). Put them behind one switch, default Developer.
2. Set the opt-in only in release.yml on main; make test.yml and trial builds stay Developer. CI should check that a default build is Developer and the release build is public.
3. Add tests that the public identifiers equal today's values and no developer value equals a public one.
4. Update docs briefly.

## Safety
Never install, uninstall, run, stop, or read the data of the public "Little Hearts" app installed on this PC. Do not run any installer. Never contact the live relay.

## Check
Run the Windows unit tests and a default app build; build the installer if it works without installing. Then `.github/scripts/format.sh windows`.

## Report
Write `docs/briefs/75-developer-windows-report.md`: short table of identifier → public / developer value, files changed, exact test results, what you could not run.
