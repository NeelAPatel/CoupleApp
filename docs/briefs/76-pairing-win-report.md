# 76.1 Windows pairing report

Checked outside the sandbox: relay 21/21, Windows core 148/148 with a local relay, avatar 15/15, app build and format clean. The "Checks" notes below are what the sandbox saw.

Windows state loading now requires the five pairing fields present in 1.0.2, rather than every current field; confirmed incomplete states still recover from a key copy. Added 1.0.2 and damaged-state coverage, and updated older partial settings fixtures. Relay alarms run link cleanup every time and schedule the earliest pending deadline or daily cleanup without delaying an existing alarm. The capacity test now seeds isolated link IDs after clearing leftover links. Keep uninstall retains the Run value; full uninstall removes it. VERSION is 1.0.5.

Checks: relay TypeScript passed. Relay tests could not start: sandbox denied worker spawn (EPERM). Windows Developer Debug build passed. Core tests: 117 passed, 20 skipped, 8 failed because sandbox registry access was denied; a subsequently added damaged-state keep test also needs a run with registry access. The Windows format script could not start Git Bash (access denied); its dotnet format whitespace command passed. The previous Developer installer compilation passed with NuGet audit disabled; installer execution, GUI, public app data, and relay deployment were not used.

Round 3 adds relay tests for silent creators and joiners after joining and after one confirmation, a creator silent alone, pinging sockets, 100 unfinished attempts, 99 links with a pending attempt, and capacity reached at final confirmation. It also adds Windows tests for expired pairing on both sides, a restored key copy rejected by the relay, and full-uninstall Run removal. No product code was changed in this round.

Round 3 checks: relay TypeScript passed using the specified Node command. The five targeted Windows expiry and restored-copy tests passed. Relay runtime tests and the registry test were not run in the sandbox; they require your unrestricted run. Re-run the full relay, Windows core, and installer checks outside the sandbox, including damaged-state keep; verify Windows Startup Apps disabled behavior. Existing 1.0.3/1.0.4 fixture coverage remains needed.

Mac must preserve released compatible states, restore a good key copy for damaged pairing state, preserve uncertain files on keep uninstall, remove stale copies when replacement fails, and reset restored unknown pairings and cancelled pairing screens. No wire format change is intended.
