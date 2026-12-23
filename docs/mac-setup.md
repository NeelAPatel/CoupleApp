# Mac setup

The Mac app is Swift and AppKit.

**Done on the MacBook** (checked 22 December 2026): Xcode 27.3, GitHub sign-in with push, Codex 0.179.0. No Mac app build or Luna run tried yet. The steps below are for setting up again.

1. Install Xcode from the App Store, open it once and accept the licence.
2. If `brew --version` fails, install Homebrew from https://brew.sh
3. Install the GitHub CLI, sign in and clone:

   ```bash
   brew install gh
   gh auth login
   gh repo clone NeelAPatel/LittleHearts
   ```

4. Open the `LittleHearts` folder in Claude's Code tab.

Check: `xcodebuild -version`, `swift --version` and `gh auth status` should all answer.
