# Relay stale-link report

| Change | Result |
|---|---|
| Activity | Both sides start with the current time; hello and disconnect refresh their side. |
| Cleanup | A daily alarm removes a link if either side exceeds `STALE_DAYS` (default 30), clears held messages, and tells connected clients. |
| Connected clients | Recent automatic ping responses, or the initial connection time, keep a side active without writing on each ping. |
| Upgrade | Existing links receive current timestamps and an alarm is scheduled on object startup. |

- `npm test`: 12 tests passed, including stale sides, held messages, connected clients, migration and alarm scheduling.
- `npm run typecheck`: passed.
- No commit or deployment was made.
