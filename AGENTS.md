# Little Hearts: rules for any coding agent

- Read `docs/plan.md` (scope and decisions) and `docs/conventions.md` (branches, commits, versions, formatting).
- Work in a worktree on a branch off `dev`. Never build on `dev` directly. `main` is for releases and needs Neel's yes.
- Windows is C# with WinUI 3, Mac is Swift with SwiftUI. No web views. Every fix covers both.
- The repo is public: never commit keys, passwords or personal details.
- Never install over, uninstall, stop, or read the data of the public "Little Hearts" app.
- A message format change is done only when both apps pass their tests.
- Once per clone, turn on the push check: `git config core.hooksPath .githooks`
- Before merging: `.github/scripts/format.sh windows` or `.github/scripts/format.sh mac`
