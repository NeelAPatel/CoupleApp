# Mac animations report

Implemented the nine native menu bar animations in SwiftUI Canvas, with a transient transparent, non-activating, click-through panel. Settings now has still previews, per-style random-set checkboxes, a first-message-of-the-day picker, and tile tests anchored to the menu bar item. Reduce Motion uses a fading heart.

Connected selection to new message IDs, persisted selection state through the existing AppModel settings, and kept reconnect replays and launch snapshots from replaying animations. Incoming animations are skipped while the panel is open, in full-screen spaces, or when the status item is not visible. Landing heart hands off to the avatar-only badge; heartbeat also pulses the status item.

Added persistent right-click Private mode. It shows the avatar-only menu bar state without changing the saved menu bar preference, suppresses animations and notifications, and still allows Settings animation tests. No screen-sharing detection or private API was added.

Verification: `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --package-path macos` passed (24 tests; the relay integration test was skipped because `COUPLE_RELAY_TEST` was not set). `bash macos/build-app.sh` succeeded.

Not verified: live visual playback, Reduce Motion appearance, full-screen versus maximized behavior, crowded/notched menu bar visibility, and settings persistence across a manual app restart. No screen recording or live relay run was done. No commit was made.
