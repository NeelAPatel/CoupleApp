# Brief: local log and "Send log" (Mac)

- `LittleHeartsCore` keeps a small log file in the app's storage folder, separate per `COUPLE_PROFILE`, capped at about 200 KB (drop the oldest lines).
- One line per event with a timestamp: connect, ready, disconnect (close code), error codes, pairing steps, unlink, message sent/acked/received by message id.
- Never log message text, tokens, keys, pairing codes, emoji or raw frames. Do not log arbitrary strings from the relay: log only known codes.
- The app's dropdown has "Send log": no upload. It opens a save panel and writes a copy to the file the user picks, then reveals it in Finder.
- Add tests: the cap, and that a full send/receive flow logs ids but no text, token or key.

Done: `bash macos/build-app.sh` passes and tests pass with
`CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --disable-sandbox --cache-path $PWD/macos/.cache/swiftpm --package-path macos`.
Do not commit. Report in under 10 lines.
