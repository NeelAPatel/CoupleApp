# Report: Windows in-app update trial

Built by Codex (two runs), then checked and fixed by Claude.

- Added: a third "Update Trial" identity, a signed update feed (ECDSA P-256 over `update.json`), download and verify, quiet install-over with `/RELAUNCH`, a signing tool in `windows/update-trial/`, and tests.
- Fixed in review: the verified installer was still open for writing, which stops Windows starting it; the signing tool could not serialise JSON.
- Core tests: 136 passed, 20 skipped (relay tests). Format script run.
- Trial on XPS (local feed, test relay): 1.1.0 updated to 1.1.1, relaunched, data folder files kept, trial removed, Developer copy unchanged.
- Not tested: clicking the buttons, a paired or named profile across an update, a tampered download against the installed app (unit tests only).
- Before release: a real signing key kept off the repo, an https feed in release builds, and deleting the downloaded installer after the update. Public and Developer builds behave as before until a feed and key are set.
