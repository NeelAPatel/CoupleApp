Implemented the Windows pairing reset. If a side quits before completing About You, it uses the existing cancel-token flow to unlink both sides. After a crash, kill, or offline quit, the next start processes the saved cancellation before reconnecting normally. Skipping About You completes onboarding.

Older installations are protected by an explicit `PairingUnfinished` marker: it defaults to false when absent and is set only for new confirmations. A test covers legacy saved state without the field, including state where About You is incomplete.

If one side has already reached the paired screen when the other quits, it returns to the start when the unlink arrives; if offline, it does so on reconnect.

The app build succeeded. Unit tests passed: **59 passed, 10 relay integration tests skipped** because no test relay was configured. NuGet vulnerability data was unavailable. No commit was made.