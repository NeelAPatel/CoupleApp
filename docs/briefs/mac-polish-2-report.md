# Mac polish batch 2 report

| File:line | Change |
|---|---|
| `macos/Sources/CoupleCore/Messages.swift:5` | Added validated optional sender names; invalid names are ignored without dropping message content. |
| `macos/Sources/CoupleCore/Storage.swift:82` | Persisted own profile, last valid partner details, and separate local overrides; migrated legacy fallback values. |
| `macos/Sources/CoupleCore/Client.swift:267` | Send own name/avatar with each message, retain valid received details, and clear partner details on unlink. |
| `macos/Sources/CoupleApp/AppModel.swift:141` | Added per-target avatar editing and return navigation that preserves the open profile draft. |
| `macos/Sources/CoupleApp/PairingViews.swift:277` | Added About you and Edit partner screens with the requested copy and controls. |
| `macos/Sources/CoupleApp/SettingsView.swift:27` | Added editable own avatar and name under You. |
| `macos/Sources/CoupleApp/EmojiPickerView.swift:36` | Shared picker now shows a larger preview for either avatar target. |
| `macos/Tests/CoupleCoreTests/CryptoTests.swift:61` | Reproduced the sender-name test vectors. |
| `macos/Tests/CoupleCoreTests/ClientTests.swift:139` | Checked profile sending, local overrides, invalid-name retention, and message clearing. |

| Check | Result |
|---|---|
| `CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang" swift build --disable-sandbox` | Passed. |
| `CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang" swift test --disable-sandbox` | Passed: 18 tests, 0 failures; relay integration test skipped because no test relay was configured. |

Could not check the screens interactively in a running app. The live relay was not used, as required.
