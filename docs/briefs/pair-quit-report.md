Implemented the Quit changes. Quit now keeps the app alive for up to five seconds while the relay confirms unlinking, and preserves the cancel token for recovery if offline. Quit also unlinks completed pairs, as required by the brief’s paired-copy scenario.

The DEBUG file hook calls the real `Quit()` method. The [end-to-end script](C:/Users/Neel/LocalProj/LittleHearts/.worktrees/pair-expiry/.e2e/pair-e2e.ps1) uses it and checks that the other copy resets before relaunch, then checks that Create code is enabled.

Verification: 60 core tests and 14 avatar tests passed; the Windows build passed. The 12 relay integration tests were skipped because no test relay was configured. The GUI was not run, as requested. No commit was made.