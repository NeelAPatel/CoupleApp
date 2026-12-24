# Brief: read run 1's logs

Run 1 followed the user's flow on 9c7e691 plus the new logging, in one process: opened from the tray, paired, real click on Confirm pair, About you, one real click on the avatar, one emoji pick, one click on the empty taskbar. On screen: the panel opened on the first click and stayed (screenshot at 2.8 s; at 0.25 s it was still fading in), the pick set the avatar, the panel closed, the outside click dismissed the app.

Logs in `.harness/`: `run1-full.log`, `run1-click1.log`, `run1-pick.log`, `run1-outside.log`. Code: `windows/LittleHearts/Views/AvatarPickerView.cs`, `DebugTrace.cs`.

The user's failure (before the delay fix): the panel showed for a split second and vanished on the first click; the second worked. Earlier evidence: Win+period was sent about 25 ms before the hidden input's GotFocus.

1. Give a timeline table of click 1 with millisecond offsets: pointer, focus changes, timers, SendInput, the emoji panel's show/cloak/uncloak/hide events (which process and window class), window activation.
2. The same for the pick and the Escape, and the outside click. Did Escape reach the app?
3. Is the fixed 100 ms delay sound? How much margin did it have, and what could still close the panel on a slower or cold first open?
4. Change code only if the logs show a fault or a clear fragility with a small, safe fix. No change is a fine answer.

Do not run the app, send input, commit or push. If you change code, build and run Core tests. Write the answer to `docs/briefs/about-you-overnight-run1.md`: tables and short bullets, no local paths, names, codes or window titles.
