# Task: the relay removes dead couple links

Work only in `server/`, `shared/protocol.md` and `docs/`. Do not commit or deploy. Run `npm ci` in `server/` first if needed; if there is no network, say so.

## Problem
A link stays in the relay forever when one or both apps were wiped or thrown away without unlinking. The surviving side keeps connecting and logging under that support ID.

## Change (`server/src/relay.ts`)
- `links` gets `seen_a`, `seen_b` (ms). Add safely at startup like `support_id`. Existing rows start at "now", so nothing is deleted on deploy.
- Set a side's value at `pair.done`, `hello` and on disconnect.
- A daily Durable Object alarm (`storage.setAlarm`) sweeps. Before judging, count a side as seen now if it has an open socket whose `getWebSocketAutoResponseTimestamp` (or, if none yet, its hello) is within the last 10 minutes.
- A link is dead when either side has not been seen for `STALE_DAYS` (wrangler var, default 30). Delete the link and both held messages, send `{"type":"unlinked"}` to a side still connected and reset its attachment, and log `unlink` with `code: "stale"`.
- Make sure the alarm is scheduled whenever links exist, including links that existed before this change, and reschedules itself. Stay within the Cloudflare Free plan: one alarm a day, no extra writes per ping.
- Logs keep the current fixed fields. No message text, keys, tokens or IPs.
- Say in `shared/protocol.md` that a link unused by either side for 30 days is removed. No app change is expected: apps already handle `unlinked`. If you find one that does not, report it; do not edit apps.

## Done
`npm test` and `npm run typecheck` pass, with tests for: dead on one side, dead on both, connected pair survives, old schema upgrade, held message removed, alarm rescheduled.
Write a short report (tables and bullets, plain words) to `docs/briefs/relay-stale-report.md`.
