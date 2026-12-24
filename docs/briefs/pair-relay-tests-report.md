Updated [RelayTests.cs](C:/Users/Neel/LocalProj/LittleHearts/.worktrees/pair-expiry/windows/LittleHearts.Core.Tests/RelayTests.cs) so the three existing tests complete or skip About you before restarting. Added a relay test verifying that restarting before About you leaves both sides unpaired.

The code confirms the reported cause: startup cancels a pair marked unfinished, and completing or skipping About you clears that marker.

Local tests passed: 59 passed, 11 relay tests skipped because `LITTLEHEARTS_TEST_RELAY` was not set. NuGet vulnerability data could not be fetched. No commit was made.