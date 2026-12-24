# Brief 9: scripted two-copy check

Computer use could not tell two identical windows apart. Write `.e2e/pair-e2e.ps1` (Windows PowerShell 5.1, UI Automation, addressing each app by process id) that runs the five steps in `pair-e2e.md` against the already built exe, with fresh profiles named `e2e-<run>-a/b`, and prints one PASS/FAIL line per step. Read the XAML and pages for the control ids.

- Never print a pairing code or message text.
- `LITTLEHEARTS_OPEN=1`. Stop only processes the script started, and stop them all at the end.
- "Quit" should use the app's real Quit command if UI Automation can reach it; otherwise kill the process and label that step "kill, not quit".
- Also support `-JoinCode <code>`: one copy joins a code made on another computer, confirms, skips About you, waits for one message and sends one. And `-KeepOpen`.
- Do not edit app code, do not commit. You do not need to run the GUI yourself (the caller will); check the script parses. Reply briefly.
