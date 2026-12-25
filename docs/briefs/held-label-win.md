# Brief: "Holding your message" stays after the partner is back (Windows)

`CoupleClient` sets `LastSent.Status` to Held when the server accepts a message while the partner is offline, and never changes it again. The Mac (`macos/Sources/CoupleCore/Client.swift`, `case "presence"` and `case "ready"`) switches Held to Sent when the partner is online and nothing is still pending. Do the same in `windows/LittleHearts.Core/CoupleClient.cs` for both frames, save it, and make sure the UI is notified.

- Only Held becomes Sent. Never touch a message still in `Outgoing`, or one with status Error.
- Add tests in `LittleHearts.Core.Tests` (no relay needed if the existing tests allow it, otherwise a relay test).
- Touch only `windows/`. Do not reformat unrelated code. Python is not installed: edit with apply_patch. Do not commit.
- Report in `docs/briefs/held-label-win-report.md`, under 10 lines.
