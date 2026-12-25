# 75 · Safe install-over (Windows) and release fixes

Read AGENTS.md, CLAUDE.md, docs/plan.md, docs/conventions.md, docs/briefs/75-developer-windows-report.md. You are in a git worktree; do not commit or push. Keep it small. Use Inno Setup's documented features before custom code.

## A. Release behaviour must not depend on public identity
Before the identity change, every installer (including test installers) was compiled with `LittleHeartsRelease=true` (LITTLEHEARTS_RELEASE): single instance, activation event, panel opens on manual launch. Now those are tied to the public identity, so a Developer installer no longer behaves like what ships. Restore: installed builds (build-installer.ps1) get release behaviour; identity and relay stay controlled only by the public opt-in. Developer and public must never signal or block each other.

## B. Opt-in name and release.yml
- Rename the Windows opt-in env var to `LITTLEHEARTS_PUBLIC=1` (same as macos/). Set it only on main.
- Mac job: it must set `LITTLEHEARTS_PUBLIC=1` on main only (drop anything macos/ no longer reads; check macos/build-app.sh and build-dmg.sh, already merged). Public artifact names are unchanged. Other builds produce "Little Hearts Developer.app" and `macos/dist/LittleHearts-Developer-X.Y.Z.dmg`; fix smoke test, upload and publish asset paths to match. The public Mac app now quits with an alert unless run from /Applications or ~/Applications, so for public builds the smoke test must copy it to /Applications on the runner. Check whether the Developer app has the same guard. The publish job's asset check must still pass for trial runs.

## C. Safe install-over
1. An installer older than the installed version refuses before writing anything (also in silent mode, with a non-zero exit code).
2. Ask the running app to quit politely (the existing quit event) instead of force-closing; wait; if it does not exit, tell the user and do not overwrite (silent: fail). Same identity only. Note 1.0.3 must also respond: check what 1.0.3 (git tag v1.0.3) listens for.
3. Only the installed copy owns the public data: a public-identity copy run from anywhere else must not read or write it.
4. Start at login survives an upgrade and a keep-pairing uninstall + reinstall with the user's choice (on or off).

Add tests where the code allows.

## Safety
Never install, uninstall, run, stop or read the data of the public "Little Hearts" app on this PC. Do not run any installer or app. Never contact the live relay.

## Check
Windows unit tests, app build, compile the Developer installer, `.github/scripts/format.sh windows`.

## Report
`docs/briefs/75-install-over-windows-report.md`: what changed per item, exact test results, what is untested, and manual test steps.
