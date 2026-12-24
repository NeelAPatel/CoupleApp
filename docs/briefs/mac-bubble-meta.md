# Mac main screen: time under bubbles, banner header

Mac only. Don't touch `windows/`. Edit `macos/Sources/CoupleApp/` (mainly `PairedView.swift`, `PanelRootView.swift`). System SwiftUI styling first, custom code last. Small diff, no extras.

1. Under each message bubble (keep the current alignment):
   - Partner's note: time only. Remove the clock icon. Keep the hover/keyboard-focus clear (X) button as it behaves now.
   - Our note: time, then status. `.sent` shows only a `checkmark` symbol (accessibility label and tooltip "Sent"). `.sending`, `.held` and `.error` stay as they are.
2. Shorter time: today "6:54 PM" (locale short time), the day before "Yesterday" (system relative date formatting), older "Dec 21" (month abbreviated and day, no year). It must update if the panel outlives midnight (`TimelineView`).
3. Banner header on the paired screen: the header (partner avatar, name, Online/Away, gear) gets a filled background (a system fill such as `.quaternary`) that runs edge to edge: touching the panel's left, right and top edges, with about 14 pt vertical and 16 pt horizontal padding inside. The rest of the content keeps its 16 pt padding. Other screens are unchanged. Offline / error notices on the paired screen go below the header. The panel is an `NSPopover` (see `AppDelegate.swift`); its height follows the content, so keep that working. Keep existing accessibility identifiers.

Check: `cd macos && swift build --disable-sandbox` and `swift test --disable-sandbox` with caches under `macos/.cache` (see `build-app.sh` for the flags). Don't commit, don't launch the app. Report in under 10 lines what changed and the test result.
