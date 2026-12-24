# Brief 3: find what calls CreateAsync without a click

Read `pair-expiry.md` and `pair-expiry-repro-report.md` first.

Finding: `pair.create sent by=user` was logged at 18:06:24 UTC, 42 s after the last Refresh click (18:05:42), while the computer-use tool was only sleeping. `by=user` means the public `CreateAsync()` ran: `PairingView.OnNewCodeClick` or `UnpairedView.OnCreateCodeClick`.

1. Investigate both possibilities from the code: (a) a real extra Click event (keyboard focus on the Refresh button, automation, anything else), (b) an earlier call that sat queued on `CoupleClient`'s gate and only sent 42 s later (what could hold the gate that long?).
2. Add logs that tell them apart, through the existing allow-listed logger: in each click handler, which handler, the button's `FocusState`, and whether a pointer press or a key (Enter/Space) was seen on it just before; in `CreateAsync`, a `requested` line before waiting for the gate. Never log codes or keys other than Enter/Space.
3. If the code shows a definite cause, fix it with a small change and a test. If not, do not guess a fix.

`windows/` only. Run `dotnet test windows/LittleHearts.Core.Tests` and build the app. Do not commit. Reply briefly: what you found, what changed, test result.
