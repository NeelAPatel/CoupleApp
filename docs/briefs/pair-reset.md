# Brief 6: reset both sides if pairing is left unfinished (Windows)

Rule: until a side reaches the main paired screen (after About you / naming the partner), if that side cancels or quits, both sides go back to the start as if they never connected. Skipping About you is not quitting.

- Implement in `windows/` using the existing unlink / cancel-token machinery. Do not change the relay.
- Cover: cancel during confirmation; quit from the app (send unlink if online); crash, kill or offline quit (unlink on next start, before anything else).
- IMPORTANT: an install that is already paired and working, including state saved by older builds without any new field, must never be unlinked by this. Say exactly how you guarantee that, and test it.
- A dropped network connection or PC sleep is not quitting.
- Add unit tests. Run `dotnet test windows/LittleHearts.Core.Tests` and build the app. Do not commit. Report briefly, including what one side sees if it finished while the other quits.
