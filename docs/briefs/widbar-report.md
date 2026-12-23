# WidBar companion for Little Hearts

**Recommendation:** a small WidBar widget that talks only to Little Hearts running on the same PC. The app does the real work; the widget is a screen and remote control.

**Status:** a plan only. Nothing has been built or tested.

## How it fits together

```
Partner  <-->  Relay  <-->  Little Hearts app  <-->  WidBar widget
                            (keys, pairing,          (shows, sends,
                             messages)                clears)
                            \________ same PC ________________/
```

| | Little Hearts app | Widget |
|---|---|---|
| Keys and pairing | Yes | Never |
| Talks to the relay | Yes | Never |
| Windows notifications | Yes | No |
| Show, send, clear a message | Yes | Yes, through the app |

The app and widget talk over a **named pipe**, which is Windows' built-in private channel between two programs on one PC.

## What you would see

**Taskbar**
- Partner's avatar and an envelope, marked when there is a new message.
- No message text by default, so nobody reads it over your shoulder.

**Flyout (opens on click)**
- Latest message and time.
- Reply box (150 characters), Send, Clear.

**When something is off**

| Situation | Widget shows |
|---|---|
| App is not running | Open Little Hearts |
| Widget not yet connected | Connect widget |
| Couple not paired | Pair in Little Hearts |
| Partner offline | Partner offline; only the latest message is kept |
| Server offline | Server offline, and whether the message is waiting or failed |
| Disconnected or unlinked | No message text at all |

## "Our code": two readings

| | A. New local code (recommended) | B. Couple's pairing code |
|---|---|---|
| What it does | Lets this widget talk to your app | Makes the widget join the link itself |
| Keys | Stay in the app | Copied into the widget |
| Two-person rule | Kept | Broken: a third member |

With A:
- The app shows a short code that works once and expires.
- You can disconnect the widget at any time.
- Unlinking or re-pairing disconnects it, so a reply can't go to the wrong person.

## The main risk

**In plain words:** any program you run on your PC runs "as you". A badly behaved one could try to **pretend to be the widget** (to read or send messages), or **pretend to be the app** (to catch the code you type).

- The code alone does not stop this, because a fake app could collect it.
- Both sides need a way to check who they are really talking to.
- We don't yet know the best way to do that with these two packages.

**So the first step is a small test with fake messages.** If we can't make that check work, we don't connect real messages.

## How WidBar works

| Topic | What the docs say |
|---|---|
| Process | Each widget is its own program, not code inside WidBar |
| Type we'd use | Standalone, with its own package (MSIX) |
| Why not "companion" | It needs a packaged main app; Little Hearts isn't packaged |
| Taskbar space | 188 wide by default; 48 high, or 26 with small buttons |
| Flyout | 390 x 480 to start; text input works |
| Settings | Saved by WidBar; we keep no messages or codes there |
| Sharing it | Signed Store package, optional WidBar catalog listing |
| Targets | Windows 11, x64 and ARM64 |
| License | The template is MIT; WidBar's own license isn't stated |

**Not answered by the docs:** maximum sizes, a full non-Store install route, and protection against other programs running as you.

## Changes needed

| Where | Change |
|---|---|
| `windows/LittleHearts/` | "Connect widget" screen and the app's end of the pipe |
| `windows/LittleHearts.Core/` | A narrow doorway: state, avatar, message, presence, send, clear |
| `windows/widbar/` (new) | The widget: package, taskbar view, flyout, its end of the pipe |
| Tests | Wrong code, strangers connecting, send after re-pair, reconnect, version mismatch |

**Repo:** keep it here for now, so the app and widget change together. The two check a version number and ask you to update if it differs. A separate repo can come later.

## Steps

| # | Step | Done when |
|---|---|---|
| 1 | Test widget and test app, fake messages | Each verifies the other; typing, restart and unlink work; a fake program and a second user are refused |
| 2 | Connect it to Little Hearts with the code | Security and re-pair tests pass |
| 3 | Taskbar view, flyout, offline states | Two real paired apps send and clear, including emoji |
| 4 | Package and write install steps | Installs cleanly and sits beside your other widgets |

## Your decisions

| # | Question | Default |
|---|---|---|
| 1 | Message text on the taskbar? | Hidden; open the flyout to read |
| 2 | Widget can open Little Hearts? | Yes, with an Open button |
| 3 | Where to build it? | This repo, `windows/widbar/` |
| 4 | Publish on the Store? | Test locally first, decide later |

## Sources

- WidBar wiki: Companion-Widgets, Taskbar-Preview, Flyout, Lifecycle, Settings, API-Reference, Packaging-and-Publishing, Quick-Start
- Template: <https://github.com/andelby/widbar-widget-template>
- Our code: `shared/protocol.md`, `server/src/relay.ts`, `windows/LittleHearts/LittleHearts.csproj`
- Microsoft: [pipe security](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights), [local IPC](https://learn.microsoft.com/en-us/windows/apps/develop/communication/interprocess-communication), [app services](https://learn.microsoft.com/en-us/windows/apps/develop/launch/app-services), [package identity](https://learn.microsoft.com/en-us/windows/apps/get-started/intro-pack-dep-proc)
- Also ruled out: app services (needs packaging we don't have) and opening the app by link (not private).
