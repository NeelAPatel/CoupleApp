# Held label Windows report

- `ready` and online `presence` now change a delivered Held message to Sent.
- Pending outgoing messages and Error messages keep their status.
- Frame handling raises `Changed`, so the UI refreshes.
- Added direct frame tests; no relay required.
- Focused test run: 6 passed.
- Full Core test run hit existing registry permission failures in cleanup tests.
- No commit created.
