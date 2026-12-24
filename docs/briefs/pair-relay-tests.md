# Brief 7: three relay tests fail on this branch

With `LITTLEHEARTS_TEST_RELAY` set, `origin/dev` passes 60/60 but this branch fails `OfflineUnlinkAndResendAfterRestart`, `PairSendOfflineLatestRestartAndUnlinkOnline` and `OfflineProfileAndHeldMessageSurviveRestart`.

Likely reason: they restart a client that never finished About you, which the new rule (`pair-reset.md`) now unlinks. Confirm that from the code. If so, make those tests finish or skip About you after pairing, and add one relay test: quit before About you, restart, both sides end Unpaired. If it is a product bug instead, fix it in `windows/`. No relay change, no commit. You may have no network; the caller runs the relay tests. Report briefly.
