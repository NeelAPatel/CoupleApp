# Windows audit fix report

- Keep permits a never-paired install with only logs, and removes its data directory.
- Keep preflight reports inaccessible files through a temporary UTF-8 report; an empty report falls back to the state and key paths.
- Toast history is cleared after successful cleanup for either choice; locked stale copies are logged without blocking startup.
- Added tests for never-paired cleanup, multiple locked paths, and locked stale-copy startup.
- Core tests: 106 passed, 20 skipped, 6 failed because the sandbox denied registry key creation, including the new keep tests.
- Installer build succeeded with NuGet audit lookup disabled after network access failed.
- Keep remains non-transactional: failures after preflight can leave partial changes; preflight cannot prevent races. Stale-copy cleanup covers known `.bad` names only.
- No commit made.
