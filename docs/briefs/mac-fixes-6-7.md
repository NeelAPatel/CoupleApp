# Mac fixes 6 and 7

Change only `macos/` (and write the report). Do not touch `windows/`, do not commit, do not switch branches.
Use Apple's documented SwiftUI way first; custom code is the last resort. Keep the diff small.

## 6. Dismiss X on the partner's message shows only on hover
`macos/Sources/CoupleApp/PairedView.swift`, the `clearPartnerMessage` button.
- Hidden until the pointer is over the partner's message row (bubble or its time line), like
  Windows (`windows/LittleHearts/Views/PairedView.xaml.cs`, ShowClearButton and the handlers by it).
- Also shown while it has keyboard focus. It must stay reachable by keyboard and VoiceOver while
  not visible (note: SwiftUI `opacity(0)` can drop a view from accessibility; handle that and say how).
- No layout shift when it appears. A short fade is fine.

## 7. Label test builds' Quit item
`macos/Sources/CoupleApp/AppDelegate.swift` shows "Quit Little Hearts". Match the rule in
`windows/LittleHearts/LittleHearts.csproj`, decided at build time:
- any git worktree: " (worktree: <top folder name>)"
- main checkout on a branch other than main: " (<branch>)", e.g. " (dev)"
- main, detached, or no git: no suffix
`macos/build-app.sh` should put the suffix in the app's Info.plist (escape it safely) and the app
reads it from Bundle.main. Keep the menu item's identifier "statusMenu-Quit Little Hearts" unchanged.

## Done when
`swift test` in `macos/` passes and `sh macos/build-app.sh` builds. Report in under 15 lines:
what changed, what you checked, what you could not check.
