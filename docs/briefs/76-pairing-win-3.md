# Brief 76.1, round 3: add the missing tests

Your report lists these as missing. Add them; change product code only if a test shows a real bug, and say so.
The server heartbeat timeout now sends `pair.failed` reason `expired` (was `cancelled`), matching the Mac half. An explicit close stays `cancelled`. Check the Windows app resets correctly on `expired` for a creator whose partner has joined, and for a joiner.

- Relay (`server/test`): silent loss of each side after join and after one confirm, creator alone going silent; sockets that keep pinging survive; 100 unfinished attempts refused, 99 links plus a pending attempt allowed, full at final confirm cancels both and leaves 100 links. Move time by editing stored deadlines or attachments rather than sleeping.
- Windows core: a restored key copy rejected by the relay (`unlinked`) ends unpaired with the copy deleted; full uninstall removes the Run value.

`npm` is absent; from `server/` run `node node_modules/typescript/bin/tsc --noEmit`. Your sandbox cannot run vitest or registry tests; I run those. Update `76-pairing-win-report.md` in place. Same limits.
