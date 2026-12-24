# Brief: two bugs found testing about-you (Windows)

Find each root cause and fix it. Change `windows/` (and `server/` or `shared/` only if the cause is there), `docs/briefs/about-you-skip-name.md` and your report. No Mac code edits (read `macos/` freely). Do not commit, switch branch, merge, push or deploy the relay. Built-in WinUI controls first, Fluent icons only. Keep changes small.

## 1. Emoji pick does not change the avatar
User's words: "i selected an emoji on about you, but i wasn't able to change my avatar."
A real hand pick from the Windows system emoji panel must work; injected text in a test is not proof. The panel inserts through the text services framework, so consider focus, a hidden or collapsed text box, which events fire, light dismiss of a flyout, and the panel inserting somewhere else (such as the name box). Check Microsoft docs. See `Views/AvatarPickerView.cs`, `AvatarEditor.cs`, and `docs/briefs/about-you-win*.md`. Check every place that uses the picker: About you, Settings own avatar, partner avatar.
If you cannot reproduce the panel, add short content-free log lines (event names, lengths) so one hand test shows where it fails, and say so.

## 2. Pairing stuck after unlink and re-pair
User's words: "Connected with code created on windows --> Unlinked from mac --> windows side went back to main screen --> created code on mac --> confirm pairing emoji was somehow already stuck on waiting for partner to pair even though i never clicked it. had to exit out/start over to exit but still doesnt work. Retrying somehow has the old code stored."
Look for confirm, pending pair, code, key or queued frame state that is not reset on remote unlink, local unlink and Start over, in the Windows app, Core and relay (`server/src`). Check the persisted profile too. Also check whether the Mac app or relay has the same fault. Write what the Mac needs in a "Mac follow-up" section of `docs/briefs/about-you-skip-name.md` (say "none" if nothing).
Add a test that reproduces the pairing bug and fails before the fix, then passes. Relay tests may run against a local relay (`LITTLEHEARTS_TEST_RELAY`, see server scripts) if the sandbox allows.

## Done
Core tests (and server tests if `server/` changed) pass, app builds, `run-test.ps1` still starts unlinked. Close only processes you started. Write `docs/briefs/about-you-bugs-report.md`, short: cause, fix, verified, not verified, Mac/relay changes needed, what to test by hand. No personal details or local user paths.
