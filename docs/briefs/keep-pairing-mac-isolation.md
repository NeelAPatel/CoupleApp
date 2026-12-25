# Test builds must never touch the installed public app

Bug: dev and test builds (`build-app.sh` without LITTLEHEARTS_RELEASE or TRIAL) use the release bundle id, so their in-app Uninstall deletes the installed app's `Application Support/io.github.neelapatel.littlehearts`, preferences plist and caches.

Fix, in `macos/` only, keep it small:
1. Dev and test builds get bundle id `io.github.neelapatel.littlehearts.dev` (build-app.sh, build-dmg.sh test DMG, and the matching non-release, non-trial `AppStorageIdentity.bundleIdentifier`). Release and trial ids do not change. Check nothing else depends on the old id.
2. Defence in CoupleCore: in a non-release build `UninstallCleanup` never removes anything named by the release identifier, and refuses that identifier as `bundleIdentifier`. Also check `KeychainLegacySecretEraser`, `FilePairTraceCleanup` and login item and notification removal for the same hazard.
3. Test it with temp roots: a non-release uninstall (keep and wipe) leaves release-named folders and plist in place.
Run `swift test --disable-sandbox` (caches under macos/.cache). Do not commit.
