# Mac emoji run 1 follow-up

## Findings and change

- **Close after pick:** Run 1 proves that resigning the receiver leaves the floating panel open. Checked the installed macOS SDK's `NSTextInputContext.h`, `NSApplication.h`, and `NSWindow.h`, and current AppKit docs through Context7. `activate`/`deactivate` describe context activation, not Character Viewer dismissal; `discardMarkedText` discards conversion state. `orderFrontCharacterPalette` opens the palette and has no documented close counterpart. Window close/orderOut calls require an NSWindow belonging to this process; run 1's panel belongs to another process. App hide is observed to work but fails the requirement to keep the popover open. No documented solution found within the constraints, so dismissal behavior is unchanged. High confidence in the observed limitation; this is not proof that no public solution could ever exist.
- **First click:** Run 1 shows an attached receiver, active app, key window, successful first-responder assignment and current receiver context, followed by an on-screen panel. The reference is assigned synchronously in both representable methods. No supported failure cause found; no speculative retry or next-turn change. High confidence that run 1 succeeded; intermittent failures remain unexplained.
- **Position:** The zero firstRect explains use of remembered placement. Real geometry and next-turn opening already caused dropped mouse picks in earlier attempts. No new documented alternative found; positioning unchanged.
- **Diagnostics only:** Added `receiver.acceptedPick` and `receiver.afterAcceptedPick` (including the responder-clear result). After each accepted pick, capture receiver state and window snapshots at 100, 500 and 1500 ms. `window.snapshot.afterPick` identifies the panel and receiver window by role, number, layer and bounds. `receiver.pickSummary` always records counts and captured popover visibility/key state, even when no matching window exists or the view detaches. Pick and click IDs correlate the snapshots. State logs now include window number/visibility and context presence. All additions use the existing `LITTLEHEARTS_DEBUG=1` opt-in and never record picked characters, text, or window titles. Panel detection uses the existing owner-name heuristic (Character/Emoji); zero matches alone cannot prove dismissal if window enumeration is unavailable or names differ.

Sources: [NSTextInputContext](https://developer.apple.com/documentation/appkit/nstextinputcontext), [orderFrontCharacterPalette](https://developer.apple.com/documentation/appkit/nsapplication/orderfrontcharacterpalette(_:)).

## Run 2

1. Use the test build with `LITTLEHEARTS_DEBUG=1`, pair two copies, confirm, open About you and click the avatar once. Check `avatar.missing`, first-responder result, `contextPresent`, current context and the existing click snapshots. Note whether one click opens the panel; if it fails, preserve this sequence before trying again.
2. Mouse-pick once. Check that the avatar updates and that `receiver.acceptedPick` is followed by `receiver.afterAcceptedPick result=true`. Without further clicks, wait at least 1.5 seconds. Match pick/click IDs across the 100/500/1500 ms records. The expected unchanged behavior is a visible receiver window and a persistent floating panel. Compare `panelCount` and panel window numbers with the screen; `windowVisible` should stay true and there should be no popover close event or flash.
3. Record panel bounds relative to the avatar from `receiver.frame`; remembered placement is still expected. Click outside only after the post-pick snapshots; verify the existing popover-close/hide behavior still dismisses the panel.
4. Repeat from a fresh launch for intermittent first-click evidence, and check the other avatar buttons. With debug opt-in absent, no new diagnostic work should run.

No app was launched; on-screen behavior remains unverified. No commit, push, branch change, or pull was performed; the brief's small Mac-only scope and existing uncommitted work were preserved.

## Validation

- Passed: `cd macos && CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang" swift test --disable-sandbox --cache-path "$PWD/.cache/swiftpm" --build-path "$PWD/.cache/build"` — 34 tests executed, 1 skipped, 0 failures.
- Passed: `cd macos && LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh` — test bundle built and signed, without launching it.
- Passed: `git diff --check`.
