# Mac handover (2026-12-23)

## Where things are

| Thing | Location |
|---|---|
| Worktree (branch `mac-app`) | `.claude/worktrees/mac-app` in the Mac clone |
| Push | `git push && git push origin HEAD:dev` (`main` is releases only) |
| App code | `macos/Sources/CoupleApp` (UI), `macos/Sources/CoupleCore` |
| UI spec, briefs | `docs/ui-spec.md`, `docs/briefs/mac-*.md` |

## Build, run, test

| Task | How |
|---|---|
| Build | `bash macos/build-app.sh` gives `macos/dist/Little Hearts.app` |
| Run two copies | Run the binary inside the app from two terminals; each takes its own profile |
| Local relay | `cd server && npx wrangler dev --port 8787` |
| Tests | `COUPLE_RELAY_TEST=ws://127.0.0.1:8787/ws CLANG_MODULE_CACHE_PATH=$PWD/macos/.cache/clang swift test --package-path macos` |
| Codex | `codex exec --ignore-user-config -m gpt-6-luna`, `workspace-write`; inside it add `--disable-sandbox` to `swift test` |

- Tests must not use the live relay (the app's default).
- Signing: the script uses the local Apple Development certificate, so the keychain stops asking. A build made inside Codex's sandbox may be ad-hoc, so rebuild outside it. Never print or commit the identity.
- Animation checks need a screen recording (`screencapture -v`, frames with ffmpeg). Window bounds don't show it.

## Done

- SwiftUI screens, native popover background and theme, resize animation, theme crossfade.
- Avatar picker with Save and Cancel, your own avatar sent to the partner, scroll memory.
- Back to the main screen 2 seconds after closing, Esc handling, outside click closes only.
- Flash on reopening fixed (focus is handed back on close).

## Open bugs and unchecked

- No reported bug is open.
- The last flash fix was built and focus-checked; tests were not re-run after it (16 passed just before).
- Unchecked: whether the resize speed feels right, Reduce Motion, Start at Login, Send log, auto-clear timing, PC to Mac with these builds, the Windows side of the avatar message format.

## Neel's preferences

- System SwiftUI styling and behaviour first, AppKit only when needed, hand-written code last.
- It is a couple's app, so feel and small details matter as much as features.
- Post only results, questions and problems.

## Audit of custom UI code

Report: https://claude.ai/artifact/9vJVjkqETRFtBQmBQ6tSYi (read-only; no cleanup approved).

| Finding | Detail |
|---|---|
| Size | About 800 of 1,557 lines are our own UI, motion or window code |
| Cheap swaps | Button style, Edit menu |
| Behaviour trade-offs | Code boxes, outside-click covers, 2 second return, Esc, right-click menu, menu bar art, theme fade |
| Structural | `MenuBarExtra` window style, a `Settings` window, `NavigationStack` |
| Keep | Emoji chooser, message bubbles, scroll memory, offline banner, Dock toggle |

**Pending question to Neel:** build a throwaway `MenuBarExtra` test first? It should check outside click, reopen flash, resize animation, Light theme and the 2 second return.

## Waiting on the avatar plan

The avatar and nickname choice flow, and the Settings Partner layout, are being planned in the "[07 Design]" thread. Don't build either until Neel approves it.
