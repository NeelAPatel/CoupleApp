# Mac: animate the Copy and Refresh buttons on the Your code screen

Change `macos/Sources/CoupleApp/` only. Use SwiftUI's built-in symbol effects (macOS 26), no hand-drawn animation.

- Copy: after clicking, `doc.on.doc` morphs into `checkmark` (`contentTransition(.symbolEffect(.replace))`), then morphs back after about 1.5 s. A second click restarts the timer. Label and tooltip read "Copied" while the checkmark shows, and VoiceOver announces it. Disabled when there is no code.
- Refresh: `arrow.clockwise` spins once per click (`symbolEffect(.rotate, value:)`).
- Refresh must stay on the Your code screen. Today `AppModel.createPairing` switches to `.waiting`, and `receive` does too while `pairingCode` is nil, so the button would vanish before it animates. Give refresh its own path: stay on `.yourCode` showing the "···-···" placeholder until the new code arrives. Errors must behave as they do now. First-time code creation must not change.
- If Reduce Motion is on, swap the icon and skip the spin.
- Do not change how `IconButton` looks or behaves elsewhere.

Then run `swift build --disable-sandbox --package-path macos` with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Do not commit, launch the app or write a report file. Reply with a few lines on what changed.
