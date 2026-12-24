# Brief 2: reproduce the early code replacement

Symptom: a pairing code (lasts 10 minutes) was once replaced about 40 seconds after creation, without Refresh being pressed.

Use your computer-use tool on the running `littlehearts.exe` window (test profile). If it is not running, set `LITTLEHEARTS_OPEN=1` and run `run-test.ps1`. Do not edit code, do not commit, and never write down a pairing code.

Try each, waiting at least 90 seconds afterwards and watching the countdown:

1. Cancel, then Create code.
2. Create code, press Copy, leave it.
3. Press Refresh once, leave it. Then Refresh twice quickly, leave it.
4. Create code, then click away so the panel closes, and reopen it from the tray.
5. Cancel, open Enter code, go back, Create code.

The log is `%LOCALAPPDATA%\LittleHearts\pair-expiry\app.log`. A replacement is a `pair.create sent` line you did not cause, or `by=timer` before 10 minutes.

Report a short table (step, what happened), then the cause if the log shows one. If a step could not be done, say so.
