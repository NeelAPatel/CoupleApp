# Pairs screens report

- Changed relay and its tests; Core client, storage and relay tests; confirm, pairing and unpaired views and first-run wiring.
- The original reported stuck confirmation was not reproduced before the fix. Source inspection showed CancelAsync sent pair.cancel after confirmation. Automated tests using two Core clients against the local relay now cover cancellation before confirmation, after one confirmation, after pairing, and an offline cancellation persisted across restart, including an offline partner reconnecting. GUI reproduction was not performed.
- Server: 13 tests passed. .NET: 55 passed, 0 skipped, including local relay integration. Debug x64 build succeeded. NuGet vulnerability lookup warned NU1900 because https://api.nuget.org/v3/index.json was unavailable.
- Built executable: `windows/LittleHearts/bin/x64/Debug/net10.0-windows10.0.19041.0/win-x64/LittleHearts.exe`.
- Remaining: reproduce the original report on the pre-fix build using two real app instances and verify the updated UI interactively. The DEBUG test-name fallback was implemented but not separately tested in Release.
