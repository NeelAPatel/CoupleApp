# Window height implementation

Navigation waits for the incoming page to load before measuring. It grows the window immediately and waits before shrinking, preserving the bottom edge where the work area allows. A newer navigation cancels the pending shrink. Content changes can grow the window during the wait; shrinking waits until it ends. User sizes remain untouched.

Frame provides no transition-finished event here, so the wait is 250 ms, matching mode 2 of the height spike. With Windows animation effects off, resizing is immediate.

The x64 app build succeeded. Core tests: 41 passed, 4 skipped. Restore warned that NuGet vulnerability data was unavailable. The app was not launched; visual timing needs Claude's verification.
