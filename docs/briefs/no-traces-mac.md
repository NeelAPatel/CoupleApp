# Brief: unlink and uninstall leave nothing; an offline Mac keeps its pairing

Read CLAUDE.md, docs/plan.md, then macos/Sources (CoupleCore: Client, Storage, Messages; CoupleApp: AppModel, AppDelegate, NotificationService, SettingsView, DebugTrace, SystemEmojiPicker), macos/build-app.sh and the tests. The Windows fix for the same requirement is on origin/claude/project-thread-p80mzs (`git show origin/claude/project-thread-p80mzs:docs/briefs/no-traces.md` and `...-report.md`, code with `git diff origin/dev...origin/claude/project-thread-p80mzs`). Match its behaviour. Smallest native change that meets each point. No new packages.

## Step 1: CoupleCore and its tests
1. Unlink (either side, a partner's unlink received on reconnect, and unlinking while offline) erases all pair keys, tokens, messages and partner data, and also event logs and rotated logs, DebugTrace files, temp/atomic-write leftovers and cached avatar/notification images. Mind log writes queued before the unlink landing after it. The only thing that may stay while offline is what is needed to tell the relay; erase it once told. Own settings and own name stay.
2. A restart, logout, sleep, network loss or app update keeps the pairing:
   a. An existing secrets/state file that temporarily cannot be read must not count as "no pairing" or be overwritten. Missing file still means none; retry briefly, then fail without overwriting. Corrupt content keeps today's behaviour.
   b. Once pair.done has arrived, restarting or quitting before About you is finished must NOT unlink; About you still shows until completed. Unfinished pairing BEFORE pair.done still cancels as today.
3. Put uninstall deletion in CoupleCore, taking every root directory (Application Support, Caches, Preferences, Saved Application State, HTTPStorages, temp, etc.) and the app's bundle id as parameters, so tests never touch real folders. Delete exact names only; never match a look-alike neighbour (e.g. littlehearts-testX). Check `git log -S SecItemAdd -- macos` for old Keychain items the app once made; if any, erasing them is part of unlink/uninstall, behind a protocol so tests never touch the real Keychain.

## Step 2: app
4. An "Uninstall Little Hearts…" button in Settings with a confirm step saying it unlinks, erases everything and moves the app to Trash. It tries to tell the relay (about 5 s limit), then deletes locally even if offline: app data folder, preferences (also removePersistentDomain), caches, HTTPStorages, saved state, logs, temp files, the start-at-login item (SMAppService), delivered and pending notifications; then moves the app to the Trash (NSWorkspace.recycle) and exits in a way that does not write any of it back. If a step fails, say so briefly.
5. Unlink also removes delivered and pending notifications, and stale ones are cleared at startup when not paired.
6. A trial build so uninstall can be tried safely: `LITTLEHEARTS_TRIAL=1 sh macos/build-app.sh` makes "Little Hearts Trial.app" with bundle id ending `.trial` and its own data folder ending `-trial`, sharing nothing with other builds (data, preferences, login item, notifications, Keychain). It must not be combinable with a release build. Release and normal builds keep today's ids and folders.

## Tests (XCTest, temp folders, fake transport or local relay)
After unlink nothing is left, both sides, this side offline and partner offline. Uninstall removes everything and only that. Restart (new Client on the same stores), reconnect after network loss, and data written by today's version keep the pairing and deliver a held message. Unreadable state is not overwritten. Restart during About you keeps the pairing. No skips.

## Do not
Do not touch windows/, server/, VERSION or the name fields/name-saving code in About you and Settings (another branch owns it). Never run the app or an uninstall. Never read, write or delete anything under ~/Library, the real Keychain, or any installed app. No internet relay. Do not commit, push or merge.

## Build inside the sandbox
`swift build --build-tests --disable-sandbox --package-path macos`. Relay tests are run by the reviewer outside the sandbox.

## Report
docs/briefs/no-traces-mac-report.md, short: before/after per scenario, what still stays (including when the app is only dragged to Trash, and what only macOS can remove), tests added, anything not verified.
