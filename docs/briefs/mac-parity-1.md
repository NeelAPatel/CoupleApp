# Mac parity fix 1: plain avatars on the main screen

Change `macos/` only. Edit `macos/Sources/CoupleApp/PairedView.swift` (and only code this change leaves unused).

- The header avatar and our own avatar beside the sent message are no longer buttons: no hover or press effect, no help tooltip, no pencil badge.
- None of the three avatars on this screen (header, received message, sent message) has a circle behind it.
- Keep sizes, spacing and layout as they are. Show "heart" as ❤️ the same way in all three.
- Keep sensible VoiceOver labels (whose avatar it is). Keep the `ownAvatar` accessibility identifier.
- Editing stays available in Settings and first-run setup; do not change those screens or `AvatarButton`.

Then run `swift build --disable-sandbox --package-path macos` with `CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang`. Do not commit, launch the app or write a report file. Reply with a few lines on what changed.
