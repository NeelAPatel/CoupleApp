# Brief: Mac polish batch 1

Read `docs/ui-polish-plan.md` (batch 1, Mac column). Change only `macos/`. Use stock SwiftUI behaviour first, AppKit only when needed; keep the change small. Do not commit.

1. Composer (`PairedView.swift`): Return sends, Shift+Return inserts a newline, in the vertical `TextField`. Note the send button has `.keyboardShortcut(.defaultAction)`, which may swallow Return. Use the system way (for example `onKeyPress` or removing the shortcut); explain your choice.
2. Trim whitespace and newlines from the draft before sending (`AppModel.swift`).
3. After pressing `Confirm pair`, stay on the Confirm pair screen with a `ProgressView` and `Waiting for your partner…`, buttons disabled for confirm (mismatch may still cancel), instead of switching to the Waiting screen.
4. Partner's message time gets a small `clock` symbol.

Then run `swift build --package-path macos --disable-sandbox` and the tests that need no relay (`swift test --package-path macos --disable-sandbox`, with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`). Never use the live relay.

Write `docs/briefs/mac-polish-1-report.md`: a short table of what changed (file:line), test results, and what you could not check.
