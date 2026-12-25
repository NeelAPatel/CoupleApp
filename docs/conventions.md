# Conventions

Agreed 24 December 2026.

## Names
| What | Rule | Example |
| --- | --- | --- |
| Branch | `type/NN-short-name`, type is `feature`, `fix` or `docs` | `fix/73-blank-name` |
| Special branches | `main`, `dev`, `ci/` (runs tests), `trial/` (practice release) | `ci/faster-tests` |
| Short name | Lowercase, hyphens, 2 to 4 words | `keep-pairing` |
| Commit message | `Area: what changed`, area is `Mac`, `Windows`, `Relay`, `Shared`, `CI` or `Docs` | `Mac: keep pairing on reinstall` |
| Thread title | `[NN Area · Where] task`; Area is one word; Where is always filled: `Mac`, `XPS`, `Ryz` or `Cloud` (no computer) | `[73 Pairs · XPS] Fix blank name` |

## Branches
Work in a worktree on a branch off `dev`. Squash it into `dev` as one commit, then delete the branch. Release from `main`.

## Versions and releases
`VERSION` holds `X.Y.Z` and both apps read it. Releases are tagged `vX.Y.Z` from `main`.

| Number that goes up | When |
| --- | --- |
| Z | Fixes only |
| Y | Something new the couple can see or do |
| X | Old and new apps can no longer talk to each other |

1.0.3 was planned before this rule, so the rule applies from the release after it.

## Formatting
Run before merging:
- C#: `dotnet format windows/LittleHearts/LittleHearts.csproj` (settings in `windows/.editorconfig`)
- Swift: `swift format -i -r macos/Sources` (settings in `macos/.swift-format`)

All existing code gets reformatted once, in its own commit, after the branch cleanup and when no other work is open. Until then, do not reformat whole files.
