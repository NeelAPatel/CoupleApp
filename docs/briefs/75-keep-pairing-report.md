# Keep pairing uninstall report

- `windows/installer/LittleHearts.iss`: interactive uninstall skips the choice and uses clean cleanup only when the app explicitly reports no pairing. Silent uninstall without `/ASK` still keeps pairing as before.
- `windows/LittleHearts/App.xaml.cs`, `DpapiStorage.cs`, and `windows/LittleHearts.Core/Storage.cs`: add a read-only pairing check; failed execution, locked or invalid files, and recovery copies are treated conservatively. Pending pairings and unlink operations also show the choice.
- `windows/LittleHearts.Core.Tests/KeyCopyTests.cs`: cover unpaired and paired state, missing primary with key copy, corrupt and locked state, and `.bad` files, including no recovery side effects.

Checks:

- Windows core tests: 107 passed, 6 failed, 20 skipped (133 total). All six failures were denied creation of isolated test registry keys; skipped tests require a relay or cross-platform setup. The new detection test passed.
- Windows avatar tests: 15 passed, 0 failed, 0 skipped. An initial concurrent build failed due to a shared build output lock; the sequential retry passed.
- Release publish succeeded; Inno Setup 6.7.3 compiled the installer successfully. Neither installer nor uninstaller was run.
- `.github/scripts/format.sh windows` succeeded outside the sandbox; Git Bash could not start inside it due to a file-mapping access error.
- Not tested: actual uninstall UI, cleanup, or silent execution; live relay and installed app were not touched. No macOS changes or tests: this is a Windows installer-specific choice.

Finding 2: **Yes, corrupt saved data can still lose a pairing.** In `windows/LittleHearts.Core/Storage.cs:166`, if the primary decrypts to a JSON object that looks unpaired (for example, key and token properties have disappeared), `LoadAsync` treats it as valid and calls `DeleteKeyCopiesAsync` at line 177, deleting the otherwise valid recovery copy. If both primary and copy are corrupt, lines 183-189 return null and `windows/LittleHearts.Core/CoupleClient.cs:89` starts with new data; later saves can replace the primary after quarantine. In contrast, persistent file read/permission errors are retried and propagated by `Storage.cs:191`, rather than treated as missing. This finding was inspected only and was not changed by this task.
