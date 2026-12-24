# Emoji close-after-pick experiment

Implemented in the shared avatar receiver and AppDelegate. Only an accepted emoji after the avatar button opened the palette triggers one hide/unhide round trip. The source window, popover, Settings and dismiss covers temporarily cannot hide; popover behavior is application-defined, then restored after two main-queue turns. Existing close cleanup and cover clicks are guarded during the round trip. No resign-active close handler exists. Ordinary text input is unaffected.

Opt-in LITTLEHEARTS_DEBUG=1 logs begin, hidden, unhidden and restored steps (including popover visibility and source visibility/key state), alongside existing accepted-pick panel snapshots and close events.

Validation: swift test passed (34 tests, 1 skipped, 0 failures); test app build and signing passed; git diff --check passed. Set CLANG_MODULE_CACHE_PATH to the workspace cache for tests to satisfy sandbox permissions.

No app launch, commit, push or branch change. Actual panel dismissal and subsequent outside-click/Escape behavior remain unverified until the manual run. Public Swift API spelling is unhideWithoutActivation().

Result of run 2: tried and failed. The panel stayed open (same window, 1.5 s after the pick); the popover survived. The code was reverted; only the logging remains.
