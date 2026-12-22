# Mac setup

Run in Terminal, one block at a time.

1. Apple's build tools (full Xcode is not needed for a desktop app):

   ```bash
   xcode-select --install
   ```

2. Homebrew, if `brew --version` fails: follow https://brew.sh

3. Node, pnpm and the GitHub CLI:

   ```bash
   brew install node pnpm gh
   ```

4. Rust (accept the default, then open a new Terminal window):

   ```bash
   curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs | sh
   ```

5. Sign in to GitHub and clone:

   ```bash
   gh auth login
   gh repo clone NeelAPatel/CoupleApp
   ```

6. Open the `CoupleApp` folder in Claude's Code tab.

Check: `xcode-select -p`, `rustc -V`, `node -v`, `pnpm -v` and `gh auth status` should all answer.
The Tauri CLI is installed per project, so there is nothing global to add for it.
