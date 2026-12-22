# CoupleApp

## Current gate
Neel approved the mockup (2026-12-22). The agreed scope is in `docs/plan.md`; don't start the real app until Neel confirms that plan is complete. Mockup code is throwaway; don't reuse it.

## Two computers, one repo
GitHub (`main`) is the only shared state. Nothing else (Claude memory, local files) crosses between machines.

- **Windows PC:** shared UI, relay server, Windows tray and popup code. Builds and tests Windows.
- **Mac:** menu bar code (`tray/macos.rs`, Mac-only config and icons). Builds and tests Mac.
- Pull before starting. Work on a short branch, commit small, push when done. Don't leave unpushed work overnight.
- Keep platform code in platform files, so the two machines rarely edit the same file.
- A change to shared code isn't done until it has been built on both machines; say which one is still unchecked.

## Who builds
Codex implements sizeable scoped tasks (`gpt-6.1-terra`, medium reasoning, `workspace-write` sandbox). Claude scopes, briefs, checks and reports. Briefs and reports go in `docs/briefs/`. Keep Claude usage low. If Codex isn't installed on a machine, ask Neel.
