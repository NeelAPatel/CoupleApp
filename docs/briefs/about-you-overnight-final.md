# Overnight result

The first click opened the emoji picker in both overnight runs. The selection reached the avatar in both. Closing the picker after selection is still unreliable. The final run left it open and needed two taskbar clicks to dismiss the app.

- No action is required this morning unless you want more investigation.
- Both permitted screen runs are used. Further screen runs need your permission.
- The next useful step is a focused log check of the close-after-selection path. A larger opening delay is not supported by the evidence.
- This report changes no app code. No app was run, and nothing was committed or pushed while writing it.

## Tonight's two runs

Both followed your flow: open from the tray, pair, confirm the pair, then open About you. There was no relaunch between pairing and About you.

| Check | First run: logging on | Final run: logging off |
| --- | --- | --- |
| First avatar click | Picker opened and stayed open | Picker opened and stayed open; screens checked at 0.25 and 2.8 seconds |
| Selection | Reached the avatar | Crown reached the avatar |
| Picker after selection | Closed | Still open two seconds later, with the crown highlighted |
| Hidden input after selection | Text arrived and was cleared | Focused and empty in the supplied observation |
| First taskbar click | Dismissed the app | Closed only the emoji picker |
| Second taskbar click | Not needed | Dismissed the app |
| Diagnostic evidence | Recorded focus, key injection and window events | No log file was created |
| Conclusion | The full flow worked in this run | Opening and selection worked; automatic picker dismissal failed |

The final result takes precedence over earlier passing close tests. It does not establish why closing failed. An empty input is consistent with the selection handler clearing it; it does not show whether Escape was scheduled or sent.

## What led here

All entries below concern the avatar picker. These are supplied history and earlier reports, not fresh tests performed for this report.

| Earlier approach | Change | Observed result |
| --- | --- | --- |
| System panel API | Replaced the development version's Windows-key-and-period shortcut | The pick did not reach the avatar |
| Added logging | No intended behavior change | Hidden input lost focus without receiving text |
| Visible input | Made the input field visible | Second click worked; first click flashed; layout moved |
| Input in the caption slot | Reserved its layout space | First click still flashed |
| Deferred focus | Moved focus work after the click | First click still flashed; outside-click dismissal was also broken by the test launcher keeping the app open |
| Restored shortcut and repaired launcher | Returned to the development picker path; removed the launcher's forced-open setting | Outside-click dismissal worked; opening still needed two clicks |
| Waited after actual focus | Sent the shortcut 100 milliseconds after input focus; sent Escape after a pick | Earlier screen tests passed, mostly after relaunching following pairing |
| Overnight checks | Used the tray-to-pairing-to-About-you flow without relaunching | First click worked twice; automatic closing worked once and failed once |

Before the focus-delay change, one screen reproduction showed a first-click flash and a successful second click. The shortcut was sent about 25 milliseconds before the input received focus. That proves the ordering problem in that reproduction. It does not prove the exact Windows action that dismissed the picker.

## What the first run's logs establish

| Evidence | Meaning and limit |
| --- | --- |
| Input focus arrived before the opening timer started | The first-click path waited for actual focus |
| Opening timer was set for 100 milliseconds | A settling delay followed focus; this is not a guaranteed Windows readiness signal |
| Shortcut injection accepted all four key events | Windows accepted the injection; this alone does not prove its recipient |
| Picker window became visible and stayed until selection | Consistent with the supplied screen observation of successful opening |
| Selected text arrived, then the input became empty | Selection reached the input and was cleared |
| Escape timer started, fired, and injected both key events | The close request was actually sent in this run |
| Picker window became cloaked about 10 milliseconds after injection returned | Strongly consistent with Escape closing it; timing alone does not prove which window consumed Escape |
| No app-root Escape event was recorded | Supports consumption elsewhere; does not rule out every native key message reaching the app |
| Later deactivation timer requested app dismissal | The outside click followed the normal dismissal path |

Logging also performed an initial window scan that took roughly 112 milliseconds before requesting input focus. With logging off, that work is absent. The focus gate and following delay remain, but the two runs do not prove timing is identical. Logging changing the outcome is a possibility, not an established cause.

## Why the final picker may have stayed open

These are code-based candidates, not diagnoses. Investigate the matching log sequence before changing behavior. The fixes below are proposals only.

| Candidate | Why the code allows it | Smallest next fix if confirmed | Smallest log check |
| --- | --- | --- | --- |
| App activation cleared the open flag before selection | Activation clears the shared flag. Selection schedules Escape only while that flag is true. Avatar updates can still run when it is false | Give the current picker interaction its own pending-close state, separate from the app's dismissal guard; consume it once on accepted selection | Record activation and flag changes through selection. Check whether text arrives with the flag false and no Escape timer starts |
| Escape was scheduled but not sent | Scheduling and timer execution are separate steps | If a timer starts but does not fire, retain and manage one close timer explicitly for the active picker | Compare timer-start and timer-fire records, then the injection result |
| Windows did not accept both Escape key events | The code records the injection count but has no recovery when it is incomplete | Handle an incomplete send as a failed close request; add only a bounded recovery for the confirmed failure | Check whether the accepted count is less than two and inspect the recorded error |
| Escape was sent but the picker did not consume it | Global key injection does not target a specific picker window; focus can change before the delayed send | If focus moved, cancel a stale close request and tie dismissal to the still-active picker interaction. If focus stayed and injection succeeded, first establish why the panel ignored it before choosing another close mechanism | Compare focus, activation, physical key state and picker visibility at timer fire and after injection. A successful count alone is insufficient |

Do not simply remove the Escape guard and send Escape for every text change. A delayed global key could act on another window after the picker has already closed. Do not raise the opening delay based on a closing failure.

## Coverage and remaining limits

| Area | Supported conclusion |
| --- | --- |
| About you in the requested Windows flow | Two first-click openings and two delivered selections; one automatic-close failure |
| Earlier Settings profile test | An earlier report records success with logging enabled |
| Settings with the final build and logging code present | Not tested |
| Partner avatar picker | Not tested, despite sharing the picker control |
| First emoji-panel use after sign-in | Not tested |
| Mac side | No Mac runs were made from this PC; earlier user feedback is not final-build verification |
| Flashing or movement | No first-click disappearance was reported tonight; still screens cannot rule out every brief visual change |
| Permission prompts | None blocked the overnight runs |
| Builds and automated tests | Earlier reports record successful Windows builds and 49 passing Core tests, with eight relay tests skipped. No new build or test was run for this report |

## Logging for a future authorized check

- Before starting the test launcher in PowerShell, set the diagnostic environment variable to one, in the same shell.
- Start the test launcher, then open the app from the tray. Repeat the same pairing flow without relaunching.
- Check the diagnostic log in the app's local-data profile folder. Keep typed text, personal details and pairing values out of the diagnostic record.
- The launcher uses direct process creation with shell execution disabled. It inherits the shell environment and overrides only the profile and test-label settings. It does not remove the diagnostic setting.
- App startup initializes diagnostics in that profile folder. The diagnostic helper reads the inherited setting and writes only when its value is one. This confirms the source-level route from the shell to the app; it is not a new launch verification.
- The launcher builds and backs up the existing test profile before starting. Use it deliberately during the next authorized check.

The exact environment setting and command are in the companion brief. They are omitted here to keep this morning report free of local paths, personal names and code snippets.

## Evidence used

- The final-report brief supplied the historical results, both overnight screen outcomes, permission limits and logging instructions.
- The first-run analysis and its opening, selection, outside-click and full logs support the timing conclusions.
- Earlier emoji investigation reports support the history and earlier build and test results.
- The picker, window activation handling, launcher, app startup and diagnostic helper support the candidate causes and environment-inheritance check.

---

# Mac overnight result (2026-12-24)

**Nothing is fixed yet.** The logging worked, the first-click failure was caught once, and one close-after-pick attempt failed and was removed. Both permitted screen runs are used.

Both runs: two test copies, local test relay, pair, Confirm, About you with no relaunch, one click on the avatar. Your normal pairing was not used.

## Runs side by side

| Step | Run 1 | Run 2 |
| --- | --- | --- |
| Build | dev behaviour plus logging | run 1 build plus the close attempt |
| First click opens the panel | **Yes** | **No**: on screen at 50 ms, gone by 100 ms |
| Second click | not needed | **Yes**, a new panel window |
| Panel place (avatar is at x1504 y152) | x740 y338 | x740 y338 |
| Mouse pick reaches the avatar | Yes | Yes |
| Panel closes after the pick | **No** (open 2.5 s later) | **No** (open 2.8 s later, with the close attempt) |
| Popover stays up after the pick | Yes | Yes |
| Click outside | popover closed, panel went away | same |

## Log findings

| Time | Run | What the log shows | Meaning |
| --- | --- | --- | --- |
| 09:14:44.748 to .763 | 1 | app active, popover key, hidden receiver became first responder, panel ordered front (15 ms) | a successful open |
| 09:14:44.783 | 1 | the receiver's text rect is zero | why the panel ignores the avatar |
| 09:14:45.063 | 1 | panel window 3667 on screen | |
| 09:14:57.256 | 1 | pick accepted, focus released | releasing focus does not close the panel |
| 09:19:54.423 to .436 | 2 | **the same state values as run 1's success** | the app's side looks correct when it fails |
| 09:19:54.484 | 2 | panel window **3667 again** (run 1's window, app since quit) | a leftover panel was reused |
| 09:19:54.528 onward | 2 | no panel window | it vanished within 100 ms |
| 09:20:09.3 | 2 | second click: new window 3710, stays | |
| 09:20:18.170 to .204 | 2 | hide, unhide, popover still shown | the round trip ran cleanly |
| 09:20:18.27 to 19.74 | 2 | panel 3710 still on screen | hiding the app this way does not close it |

## What it means

| Fault | Cause | How sure | Possible next step (not built, not tested) |
| --- | --- | --- | --- |
| First click fails | macOS's emoji helper outlives our app. A leftover panel from earlier appears and is dropped at once; the next click makes a fresh one | One failure observed. Likely, not proven | About 150 ms after a click, if no emoji panel is on screen, open it once more. It relies on reading window owner names |
| Panel far from avatar | The receiver reports a zero rect, so macOS uses its remembered place | High | Reporting a real rect gives the small picker beside the avatar, but earlier tests lost mouse picks in it |
| Panel stays after a pick | macOS has no documented close call for this panel | High that there is no direct call | Choose: keep the system panel and close it by hand, or replace it with a small emoji grid of our own, which fixes all three faults |

**Decision for you:** keep the system panel on Mac, or build our own small emoji grid? My advice is the grid.

## Limits

- Run 1 did not reproduce the first-click failure; run 2 did, once.
- Logging itself adds about 70 ms before the panel opens, so timing differs slightly from a normal run.
- Settings and partner avatar pickers were not run.
- Real mouse clicks were scripted; no pixel check for flicker.
- After run 2 the failed close attempt was removed. That last build passes the tests (34, 1 skipped) but was not opened on screen.

## Turning logging on

From the worktree, after building the test app:

```sh
LITTLEHEARTS_DEBUG=1 sh macos/run-test.sh
```

The log is `debug.log` in the test profile's folder under `~/Library/Application Support/io.github.neelapatel.littlehearts/`. Full run logs: `mac-emoji-run1-log.md`, `mac-emoji-run2-log.md`.
