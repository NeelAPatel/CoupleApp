The early replacement reproduced during the refresh test. The log records an unrequested creation 41.7 seconds after the second refresh, marked `by=user`.

| Step | What happened |
|---|---|
| 1. Cancel, then Create | Countdown continued; no unrequested creation appeared in the log during the observation. |
| 2. Create, then Copy | Copy showed “Copied”; no unrequested creation appeared during the observation. |
| 3. Refresh once | Countdown restarted as expected; no additional creation appeared during the observation. |
| 3. Refresh twice | Two requested creations were followed by an extra `pair.create sent by=user` at 18:06:24 UTC, 41.7 seconds after the second. The two clicks were about six seconds apart, so this did not fully reproduce a rapid double-click. |
| 4. Close and reopen from tray | Could not complete: switching away to another window was denied by computer-use access controls. |
| 5. Cancel, Enter code, Back, Create | No unrequested creation appeared in the log during the observation. The last two countdown readings were both 9:01, so the display observations alone are inconclusive. |

The log identifies the extra request as `by=user`, but does not establish what triggered it. It shows no early `by=timer` event for that replacement. No code was edited or committed.