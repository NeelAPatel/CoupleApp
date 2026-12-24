# Brief 8: two-copy check on Windows

Two copies of `littlehearts.exe` are running (profiles `e2e-a`, `e2e-b`); their PIDs are at the end of this file. Use computer use. Do not edit code or commit. Do not write down pairing codes. Do not touch any other `littlehearts.exe` PID.

To relaunch a copy (PowerShell, from the repo root): `$env:LITTLEHEARTS_OPEN='1'; $env:LITTLEHEARTS_PROFILE='e2e-a'; Start-Process windows/LittleHearts/bin/Debug/net10.0-windows10.0.19041.0/win-x64/LittleHearts.exe`. Quit from the app's own Quit command if you can reach it. If not, `Stop-Process` its PID and say that this tested a kill, not a quit.

1. Create in A, enter a wrong code in B, then the right one: it should reach the emoji screen without restart.
2. Cancel at the emoji screen on one side: both return to start.
3. Pair again, confirm both, then quit B at About you: A returns to start. Relaunch B: it is at start.
4. Pair again, skip About you on both, send one message each way.
5. Quit and relaunch B: both still paired.

Report a table: step, expected, what happened (pass, fail or not done). Say what you could not do.

e2e-a PID 19852
e2e-b PID 8648
