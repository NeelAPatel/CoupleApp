# Mac emoji diagnostic logging

Implemented logging only; picker activation, selection and dismissal behavior is unchanged.

`DebugTrace.swift` owns the opt-in logger, notification observers, mouse monitor and delayed snapshots. With `LITTLEHEARTS_DEBUG` absent or not exactly `1`, it creates no observers, delayed work or log file. Calls guard before collecting diagnostic state or formatting fields.

Logs include avatar activation steps and missing view/window returns; responder transitions and results; insert length, emoji classification and acceptance; superclass firstRect results; receiver screen frame; snapshots at 50/100/300/600/1000/2000 ms with newly visible windows and Character/Emoji owners; app activation, window key transitions, popover close notifications, dismiss cover clicks and local left mouse clicks. Window snapshots contain owner, number, layer and bounds, never titles. Text, names from app data, selected characters, pairing codes and keys are excluded. Lines contain wall time with milliseconds, event and key=value fields. Click IDs correlate delayed snapshots.

Log path: `~/Library/Application Support/io.github.neelapatel.littlehearts/<StorageProfile.component(COUPLE_PROFILE)>/debug.log`. The default profile is `default`; the test launcher uses `about-you-<build-id>` in this worktree.

Enable and launch an already built test app from the repository root:

```sh
LITTLEHEARTS_DEBUG=1 sh macos/run-test.sh
```

The launcher forwards the opt-in using `open --env`.

Validation: 34 Swift tests executed, 1 skipped, 0 failures, using repository-local caches and `--disable-sandbox` (plain `swift test` was blocked by cache permissions and nested sandbox restrictions):

```sh
cd macos
CLANG_MODULE_CACHE_PATH="$PWD/.cache/clang" swift test --disable-sandbox --cache-path "$PWD/.cache/swiftpm" --build-path "$PWD/.cache/build"
LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh
```

The test app build passed. No app launch or interactive emoji reproduction was performed, per the brief. No commits, branch changes or pushes were made.
