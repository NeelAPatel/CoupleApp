# Task: support ID and privacy-safe relay logs

Work in `server/`, `shared/protocol.md` and `docs/plan.md`. Do not commit or deploy. No network; dependencies are installed.

## Support ID
- A link's support ID is the pairing code that B joined with (stored without hyphen). It grants nothing once used.
- Keep it on the pending pairing and the link. A new pairing code must not equal the support ID of any existing link or pending pairing.
- Send it as `"supportId"` in `pair.done` and in `ready`.
- The deployed Durable Object already has tables without this column: add it safely at startup (and test that an old schema upgrades). Old links without one get `supportId` omitted.

## Logs
- One `console.log` of a small object per event: `{event, supportId, id?}` with events `pair.done`, `connect`, `disconnect`, `message.stored`, `message.delivered` (on ack that deleted it), `unlink`, `error` (add `code`). `supportId` omitted when not yet known. `id` is the message UUID, only for message events.
- Never log tokens, hashes, keys, boxes, codes that are still unused, IP addresses, URLs, headers or raw input.
- Put logging in one small module with a fixed set of fields so nothing else can slip in.
- `wrangler.jsonc`: observability enabled, `logs.enabled` true, `logs.invocation_logs` false, traces off. Check the installed wrangler's config schema.

## Docs
- `shared/protocol.md`: add `supportId` to `pair.done` and `ready`; apps save it and show it.
- `docs/plan.md`: under privacy, say what the relay logs and keeps (7 days on Cloudflare Free), and that each app keeps a local log (connects, errors, message IDs; never text, token or keys) with a "Send log" button and shows the support ID. Replace the line saying request logs are off only as far as needed to stay accurate. Keep it short.

## Done
`npm test` and `npm run typecheck` pass, with tests for supportId, the upgrade and that logged objects only hold the allowed fields. Append a few lines to `docs/briefs/relay-report.md`.

## Also: 6-character code
Neel changed the pairing code from 8 to 6 characters (same alphabet), shown `XXX-XXX`. Update the relay, tests and `shared/protocol.md` to match; `supportId` is therefore 6 characters. Update the code length anywhere else it is stated (`git grep`), including `docs/plan.md`.
