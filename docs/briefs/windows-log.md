# Task: local log and "Send log" (only `windows/`)

- A small log file in the profile folder (`app.log`): time, connect/disconnect (with close code), state changes, relay error codes, exception type names, and message IDs for sent/received/acked. NEVER message text, tokens, keys, pairing codes, emoji, or the relay URL; never exception messages.
- Core stays platform-neutral: a tiny logging interface or callback in `LittleHearts.Core`; logging must never throw or block the client. Cap the size (about 256 KB, keep one old file).
- A "Send log" button in the panel (paired and unpaired views, quiet style). Nothing is uploaded: it opens the log's folder in Explorer with the file selected, so the user can send it themselves.
- A test showing that a pair-and-send flow writes IDs and no message text or token (relay-gated like the others), plus a size-cap test.

One statement per line. Finish with clean `dotnet build windows/LittleHearts --no-restore` and `dotnet test windows/LittleHearts.Core.Tests --no-restore`. No report file.
