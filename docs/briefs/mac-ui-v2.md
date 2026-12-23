# Brief: the approved UI in SwiftUI (Mac)

Rebuild the Mac app's UI. `docs/ui-spec.md` is the spec and wins over the prototype in `mockup/ui-v2/` (read `views.js`, `app.js`, `mac.css`; do not port web code). Follow its Mac control mapping: SwiftUI with native controls, `NSStatusItem` + `NSPopover` + `NSHostingController`, right-click `NSMenu` (Open, Settings, Quit), deployment target macOS 26. Do not touch `windows/`, `server/`, `shared/` or `mockup/`.

## Screens
First run, Your code, Enter code (six cells drawn over one hidden field), Confirm pair, waiting states, Code not valid, Name your partner (after pairing; Continue or Skip), Edit partner, Paired, emoji picker, Settings, unlink confirmation, server offline and Update needed notices. No "partner unlinked" view: go to First run.

## Core behaviour (`CoupleCore`, with tests)
- Local partner name (max 24, default "Partner") and avatar (any emoji), stored locally only, cleared on unlink.
- Keep our last sent message (text, time, status) across restarts, shown in its own bubble; cleared on unlink. Status: sending (no `sent` yet, connected), held (stored by relay while partner offline, or waiting because server is offline; text "Holding your message"), sent, error. It must never replace the partner's message.
- Partner presence is separate from server status: use `ready` / `presence`; also set partner online on `pair.done` (both are connected then, and the relay sends no presence at that point). Unknown while the server is offline. No protocol change.
- Recent emoji. Auto-clear of the partner's message: never (default), 1, 8, 24 hours, counted from receipt, surviving restart.
- Keep the Keychain service and storage folder names unchanged so existing pairings survive.

## Settings
Partner name, avatar, theme (System/Light/Dark), auto-clear, start at login (`SMAppService`), Send log, Unlink, Quit. Leave out the notification, hide-text, sound and quiet switches until notifications exist.

## Details
- Accent colour defined in one place. Emoji only for avatars and messages; SF Symbols elsewhere. Icon buttons have `.help` and accessibility labels. Main button on the right.
- Reply: Return sends, Shift+Return adds a line, 150 character limit, counter from 120. Cut/Copy/Paste/Select All work.
- The popover sizes to its content with no empty or zero-sized states; typing, focus and cursor survive incoming updates.
- Menu bar item: round avatar and partner's message (about 30 characters).
- Give every interactive control an `accessibilityIdentifier`.

## Done
`bash macos/build-app.sh` passes and tests pass with
`CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos`.
Split the UI into several files. Do not commit. Report in under 20 lines, including anything in the spec you left out.
