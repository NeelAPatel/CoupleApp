Updated [pair-e2e.ps1](C:/Users/Neel/LocalProj/LittleHearts/.worktrees/pair-expiry/.e2e/pair-e2e.ps1) with `-CreateCode`. It writes the throwaway code to `.e2e/code.txt`, runs the requested pairing and message flow, and honors `-KeepOpen`.

Receive checks now require a new `message_received` line in the receiving copy’s `app.log`.

PowerShell parsing passed. The GUI was not run.