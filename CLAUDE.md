# Little Hearts

## Current gate
Neel approved the mockup and confirmed the plan in `docs/plan.md` is complete (2026-12-22). Building can start, in the plan's build order. Mockup code is throwaway; don't reuse it.

## Two computers, one repo
GitHub is the only shared state: work merges into `dev`, and `main` holds releases. Nothing else (Claude memory, local files) crosses between machines.

- **Windows PC:** message format, relay server, Windows app (C# / WinUI 3). Builds and tests Windows.
- **Mac:** Mac app (Swift / SwiftUI, AppKit only where needed). Builds and tests Mac.
- Pull before starting. Work on a short branch and push when done. Don't leave unpushed work overnight.
- Keep each app in its own folder (`windows/`, `macos/`), so the two machines rarely edit the same file.
- A change to the message format isn't done until both apps pass its tests; say which one is still unchecked.

## Commits
Keep them few: one commit for each finished piece of work, not one for each small edit or reply. During a discussion, save the file as you go and commit once at the end.

The repo is public. Never commit keys, passwords or personal details.

## Who builds
Codex implements, always in the `workspace-write` sandbox. Pick the model by how complex the task is:
- `gpt-6-luna`, high or xhigh reasoning: narrow, well-defined tasks.
- `gpt-6.1-terra`, medium reasoning: larger or trickier tasks.
- Sol: only when Neel approves that particular task.

Claude still does its Project work: the coordinator splits and tracks work, and each thread scopes, briefs, checks and reports. Use the Codex plan as much as possible for the heavy lifting, including reading many files, debugging and running tests. Briefs and reports go in `docs/briefs/`. Keep Claude usage low. If Codex isn't installed on a machine, ask Neel.

## Conventions
Follow `docs/conventions.md` for branch names, commit messages, versions and formatting.
