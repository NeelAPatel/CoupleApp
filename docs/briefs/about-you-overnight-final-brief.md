# Brief: final overnight report (write only, change no code)

Write `docs/briefs/about-you-overnight-final.md` for the user to read in the morning: detailed tables and structured bullets, plain words, short sentences, no local paths, names, codes. Lead with the outcome and what they need to do. Sources: `about-you-overnight-run1.md`, `about-you-emoji*.md`, the code, `.harness/run1-*.log`, and the facts below. State only what these support; mark guesses as guesses. Do not run the app, commit or push.

## Facts
History before tonight (all on the avatar picker):
| Version | What changed | User's or screen result |
| earlier about-you (f1cbcf8) | Windows emoji panel API replaced dev's Win+period | pick did not reach avatar |
| 99875b6 | logging only | hidden box lost focus, no text |
| cac0744 | visible field | worked on second click; first flashed; layout moved |
| 05c7bb9, ccd93f0 | field in caption slot; deferred focus | first click still flashed; ccd93f0 also: click-outside broken (test launcher kept panel open, from f1cbcf8) |
| 656d539 | back to dev's Win+period; launcher fixed | click-outside fine; still double click |
| 9c7e691 | send keys 100 ms after GotFocus; Escape after pick | worked in earlier screen tests, which mostly relaunched after pairing |

Before 9c7e691, one screen reproduction: first click flashed, second stayed; keys were sent about 25 ms before GotFocus.

Tonight, run 1 (logging on, 9c7e691 behaviour, the user's flow: open from tray, pair, Confirm pair, About you, no relaunch): first click opened and stayed; pick set avatar; panel closed; click on taskbar dismissed app.
Tonight, run 2 (final, same flow, started with run-test.ps1, logging OFF, no log file created): first click opened and stayed (screens at 0.25 s and 2.8 s); picked crown; 2 s later panel still open with crown highlighted and the hidden field focused and empty; first taskbar click closed the emoji panel but not the app; avatar showed the crown; second taskbar click dismissed the app. So: Escape did not close the panel this time. No logs, so the cause is unknown. From the code, list candidate causes (for example EmojiPanelOpen being reset by window activation so Escape is never sent, or Escape sent and not taken by the panel) and the smallest next fix and log check for each.
Both runs allowed by the user are used. No further screen runs until they say so.

Not tested: partner avatar picker, Settings picker under the final build with logging code present, a cold start of the emoji panel (first use after sign-in), the Mac side (the user's "each side": no Mac runs were made from this PC).
How to turn logging on: set LITTLEHEARTS_DEBUG=1 before starting; it writes debug.log in the profile folder under %LOCALAPPDATA%\LittleHearts\<profile>. In PowerShell: `$env:LITTLEHEARTS_DEBUG='1'; .\.worktrees\about-you\run-test.ps1`, then open from the tray. Check in run-test.ps1 / App code that the variable reaches the app.
Permission prompts: none blocked the overnight runs.
