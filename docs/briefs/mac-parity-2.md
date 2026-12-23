# Mac parity fix 2: default avatar 😚

Change `macos/` only. No change to the message format or `windows/`.

When no avatar has been chosen, the Mac app uses 😚 instead of showing blank, the way Windows uses 😇 (see `DefaultAvatar` in `windows/LittleHearts.Core/CoupleClient.cs`, read only):

- Our own avatar: shown as 😚 everywhere, and sent to the partner as 😚 with messages.
- The partner's avatar: shown as 😚 when they have sent none and there is no local override. A real or overridden avatar always wins.

Do it in one place in `CoupleCore` (one constant, applied where public state and outgoing content are built), not in each view. Do not write the default into storage, and do not treat it as a local partner override. Keep the legacy "heart" handling working. Update or add a focused test.

Then run `swift build --disable-sandbox --package-path macos` and `swift test --disable-sandbox --package-path macos` with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Tests must never use the live relay; relay tests may skip. Do not commit, launch the app or write a report file. Reply with a few lines on what changed and the test result.
