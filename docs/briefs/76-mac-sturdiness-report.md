# 76.2 Mac sturdiness report

- A, damaged data: a secrets file with `pair-confirming` but no credentials now counts as damaged and is restored from the key copy. Keep-pairing uninstall keeps the set-aside `.bad` files. Truncated, garbage and unreadable files were already recovered or left alone; tests added for truncated ones.
- B, old key copy: a copy that can no longer be updated (unusable credentials, or the write fails) is removed. 1.0.3 writes the same copy, and 1.0.2 leaves the main file unpaired after unlink, which makes the newer app delete the copy.
  Not covered: an older app without the copy (1.0.2) re-pairs, then its main file is damaged before a newer app ever opens it. The old copy would be restored and the relay then decides.
- C, drop while pairing: no Mac code change. Tests show both screens reset on `pair.failed`, before and after confirming and after reconnecting. Server request (76.1): drop an unfinished pairing after about 90 s without a heartbeat and send the existing `pair.failed` (`reason: "expired"`) to the other side, or on its next connection.
- D, trim: release build is Apple silicon only, symbols stripped before signing, `LSMinimumSystemVersion` 26.0.

By hand: keep-pairing uninstall and reinstall, downgrade to 1.0.3 and back, and drop one side mid-pairing on two real devices once the relay change is in.
