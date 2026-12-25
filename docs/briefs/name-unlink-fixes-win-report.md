# Windows name and unlink fixes

- Disable Continue and own-profile Save for blank or whitespace-only names; reject blank profile completion in core.
- Recreate onboarding with the account name and default avatar; Skip saves and displays the account name.
- Clear profile, pairing data, messages, avatar, pairing code and cached page/editor drafts on unlink or pairing reset; retain app preferences.
- Added tests for blank names, Skip, avatar removal, incoming unlink, unfinished pairing and pending-unlink recovery.
- Windows app build: passed (0 warnings, 0 errors).
- Core suite: 102 total; 82 passed, 1 failed, 19 skipped. The cleanup registry test failed because sandbox registry access was denied. 17 relay tests and 2 cross-platform tests skipped; local Wrangler/Node is unavailable and no live relay was used.
- Avatar suite: 15 passed.
- UI behavior was not manually verified; the installed app was not launched. Windows' system emoji picker owns its recent emoji history, which this app does not store or clear.
- NuGet vulnerability lookup was unavailable during test restore.
- Rerun outside the sandbox (excluding cross-platform tests): core 83 passed, 0 failed, 17 relay skipped (no Node here); avatar 15 passed. The registry cleanup test passes.
