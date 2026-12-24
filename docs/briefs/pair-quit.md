# Brief 10: tray Quit does not unlink

Hand test: quit Windows at About you. The other side stayed paired until Windows was next launched. Windows log: `state Unpaired` then `disconnected` 15 ms later, and no reconnect: the process exited before the cancel-token handshake sent `unlink`.

Likely cause (verify): `App.ShutdownAsync` disposes the tray and closes windows before awaiting `client.QuitAsync()`, so the app can exit mid-await. Also `CancelAsync` aborts the socket and relies on a reconnect with 1 s backoff.

- Make Quit deliver the unlink before the process exits: hide the UI at once if you like, but keep the app alive until the relay confirms, with a timeout of about 5 s. If offline, keep the saved cancel token so next start finishes it (that path must still work and leave a usable start screen; check that too).
- Add a DEBUG-only hook so a script can trigger the real `Quit()`: when the file named by `LITTLEHEARTS_TEST_QUIT_FILE` appears, call it.
- In `.e2e/pair-e2e.ps1`, use that hook for every "quit" step and require the other copy to reset within 10 s BEFORE the quit copy is relaunched. Then require the relaunched copy to show an enabled Create code button.
- Add unit or relay tests where possible. `windows/` and `.e2e/` only, no relay change, no commit. Run unit tests and build. Do not run the GUI; the caller will.
