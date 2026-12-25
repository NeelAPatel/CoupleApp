# Brief: unlink and uninstall leave nothing; an offline PC keeps its pairing (Windows)

Read CLAUDE.md, docs/plan.md, then windows/LittleHearts.Core (CoupleClient, ClientLogging, Storage), windows/LittleHearts (App.xaml.cs, NotificationService, LoginRegistration, DpapiStorage, PanelWindow window-size.json, DebugTrace) and windows/installer/LittleHearts.iss. Smallest change that meets each point. No new packages.

## Required
1. Unlink (either side, including a partner's unlink received on reconnect, and unlinking while offline) erases all pair keys, messages and partner data, and also: app.log, app.log.1, debug.log, notification-avatar-*.png, state.dat.*.tmp, and the Action Center entry. No log line written before the unlink may survive it (the logger is queued on the thread pool: mind the race). The one thing that may stay while offline is what is needed to tell the relay (Token + UnlinkPending). Own settings stay. Also clear stale toasts/avatar files at startup when not paired.
2. Uninstall removes every file and registry value the app made. The installer runs `LittleHearts.exe --uninstall` (hidden, waits) before removing files. That mode: asks a running instance of the same user to quit (named event; wait for it; installer-level force kill as fallback), tries to send unlink to the relay with a short timeout (about 5 s), then deletes locally even if offline: all of %LOCALAPPDATA%\LittleHearts, toast history for each AUMID, HKCU\Software\Classes\AppUserModelId\LittleHearts and LittleHearts.*, HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\LittleHearts and LittleHearts.*, and the Run value. Never match unrelated keys (e.g. LittleHeartsX). It must not show UI or start the tray. An UPDATE (running a newer installer over the old one) must not do any of this.
   Put the deletion logic where a test project can reach it, taking the root folder and registry base key as parameters, so tests never touch the real profile or real keys.
3. A restart, sleep, logout, network loss or app update keeps the pairing:
   a. AtomicFileStorage.LoadAsync must not treat a temporary read failure (IOException/UnauthorizedAccessException on an existing file) as "no pairing", which later overwrites state.dat. Missing file still means null; retry briefly, then fail startup without overwriting. Corrupt content keeps today's behaviour.
   b. Once pair.done has arrived, restarting or quitting before About you is finished must NOT unlink (today PairingUnfinished causes that). Unfinished pairing BEFORE pair.done still cancels as today. About you must still be shown until completed. Make this a change that is easy to drop on its own.
4. Tests (Core and/or Avatar test projects, local relay): after unlink nothing is left, for both sides, partner offline and this side offline; the uninstall cleanup removes everything and only that; restart and reconnect keep the pairing and deliver a held message; saved data written by the current build still loads; an unreadable state.dat is not overwritten; restart during About you keeps the pairing.

## Do not
Do not edit windows/LittleHearts/Pages/NamePartnerPage.xaml.cs, macos/, VERSION (another task owns them), or server/src (report relay gaps instead). Do not run an installer or uninstaller, do not run the app, do not touch the real %LOCALAPPDATA%\LittleHearts or real registry keys. Never use any relay on the internet. Do not commit, push or merge.

## Test
A local relay is at ws://127.0.0.1:8797/ws (set LITTLEHEARTS_TEST_RELAY and COUPLE_RELAY_TEST).
dotnet test windows/LittleHearts.Core.Tests -c Release --filter "FullyQualifiedName!~CrossPlatformTests"
dotnet test windows/LittleHearts.Avatar.Tests -c Release
dotnet build windows/LittleHearts -c Release -p:Platform=x64 -p:LittleHeartsRelease=true
A skipped test is a failure. If the sandbox blocks something, say exactly what.

## Report
docs/briefs/no-traces-report.md, short: what changed, test counts, what the Mac app must do to match, what still is left behind and cannot be removed.
