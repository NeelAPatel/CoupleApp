# Little Hearts: agreed plan (22 December 2026)

A dead simple, robust app for one couple to send each other a short "thinking of you" message over the internet. Mac and Windows. The mockup in `mockup/` is approved. The app and repo are named Little Hearts (`LittleHearts`).

## What it does
**Pairing**
- Link to exactly one person with a generated code (one-time, expires in 10 minutes). The code can be refreshed by hand and refreshes by itself when it expires.
- Unlink/reset at any time, from either side alone. Unlinking stops both sides and clears messages.
- Unlinking takes a two-step confirmation saying it can't be undone and you'd have to pair again.
- A local key copy can restore pairing on the same computer; a new or lost computer needs unlinking and pairing again.
- Reconnects by itself after a restart.

**Messages**
- Up to 150 characters, emoji included.
- A message stays until the receiver clears it or their auto-clear timer runs out (never by default, or 1, 8 or 24 hours).
- If the partner is offline, the server holds only the latest message and delivers it later (confirmed 22 December 2026). The app shows no notice about this (removed 23 December 2026).
- Each person picks the avatar that represents their partner.

**Presence:** shows whether the server is online and whether the partner is online.

**Mac**
- Menu bar item: circle avatar and message text (about 30 characters fit).
- Dropdown: avatar spanning two rows, message, timestamp, Send and Clear buttons.
- Small, simple animation on a new message.

**Windows**
- System tray app. Clicking the icon opens the same message panel.
- Heart badge on the icon for 24 hours after a message arrives.
- Only the release workflow on `main` opts into the public Windows identity. Other Windows builds use separate “Little Hearts Developer” app, installer, data, startup, notification, mutex, and WidBar identities and the test relay.

**Notifications:** read-only native notifications; Mac is off by default, Windows is on by default. Connecting the WidBar widget comes later. Each person sets their own.
- Uses native OS features. Lock-screen behaviour is left to the OS notification settings.
- "Hide message" switch: the text says "wants to say something!".
- "Hide partner name" switch: the title says "Your partner" and the partner's face is hidden.
- Windows uses the built-in `Windows.UI.Notifications` API: the Windows App SDK one fails on a PC without the full runtime. Clicking a notification after quitting the app does not reopen it (for now).
- Sound and popups are left to the OS notification settings; no switches of our own.
- Mac menu bar set to "Avatar only" shows a small heart for a new message.
- No automatic Do Not Disturb or Focus detection.

## Privacy and safety (requirements)
**Nobody but the two partners can read messages**
- End-to-end encryption. Keys are made on each computer and never leave it.
- The server, and whoever runs it (including Neel), only sees scrambled text. It deletes a held message once delivered.
- Relay logs contain event names, support IDs, message IDs and error codes; message text is never logged. Cloudflare keeps logs for 7 days on Free. Each app keeps a local log of connects, errors and message IDs (never text, token or keys), with a “Send log” button, and shows the support ID.

**No stored IP addresses**
- A link is stored as two random IDs and their public keys, not IP addresses. The server sees an IP only while a connection is open and does not record it.
- Cloudflare invocation logs are off; explicit relay event logs are enabled.

**Unlinking**
- Deletes the link, any held message and the keys straight away. A partner who is offline is told on reconnect.
- The relay also removes a link when either side has not connected for 30 days (dead pairings; added 23 December 2026).

**No wrong recipient**
- Exactly two people per link. The server delivers only within that link.
- Messages are encrypted for the partner's key, so no one else can open them.
- Pairing codes are six-character, single-use and expire. Before a link completes, both screens show the same few emoji and both people confirm they match.

## Branches and releases (decided 22 December 2026, details to be discussed)
- This repo is public (since 22 December 2026), so the app can read its releases.
- Changes are made in worktrees off a `dev` branch and merged into `dev` for final testing.
- `dev` is merged into `main` to cut a release. CI on GitHub runs on `main`; if everything passes, it creates a release with the Mac and Windows installers.
- Still open: how to test a full installation on `dev`, using CI and looped runs where possible.

## Installing and updating (decided 22 December 2026)
- Updates are manual. No paid Apple account for now. An in-app update button is planned for 1.1.0.
- Releases are published on GitHub from `main`. The app checks GitHub for a newer release and tells the user.
- Windows: the app fetches the new installer and the user runs it.
- Mac: the app opens the GitHub repo page, where the top of the README explains the security warning.
- The app says "Update needed" if the two versions can no longer talk.

## Design rules
- All in-app text is short and concise.
- Follow Apple's Human Interface Guidelines on Mac and Microsoft's Fluent / WinUI 3 guidance on Windows whenever possible.
- No embellishments until the core product is complete.

## Later, not now
- Windows panel: page-height changes use a timed snap: grow before the view transition, then shrink after 250 ms. Settings now has a separate window and does not resize the panel. Connected animations remain removed; revisit later.
- Custom notification bubble (smaller size, hover to reply or dismiss).
- Themes, borders, backgrounds, accessories. Leave room for them.
- Proposed, not decided (25 December 2026): a new release never locks out existing users. Pairing, messages and unlinking stay the same in every version unless security requires a break. For extra features, each app lists what it supports (encrypted, to its partner) and a feature turns on only when both have it. Comes with the update loop (1.1.0).

## Code and working rules
- Two native apps and a small relay server (decided 22 December 2026; replaces the Tauri proposal). Go native wherever possible, no web views.
  - Windows: C# with WinUI 3 (Windows App SDK).
  - Mac: Swift with SwiftUI, AppKit only where needed (decided 22 December 2026; replaces AppKit). Requires macOS 26.
- The screens, layout and controls are in `ui-spec.md`, which wins over `mockup/` where they differ.
  - No shared app code. Both follow one written message format, and shared tests and lint rules check that features match and the two can talk to each other.
- Relay server host (decided 22 December 2026): Cloudflare Free plan with no payment method, so going over a limit fails requests instead of billing. Turn request logs off, let idle connections sleep, and cap the number of pairs. Cloudflare itself still sees IP addresses while connected.
- Claude scopes and checks. Codex builds (models in `CLAUDE.md`). Claude threads use Sonnet medium when possible.
- Windows PC does shared, server and Windows code. MacBook does Mac code and testing. GitHub is the only shared state.

## Proposed build order
1. Message format, relay server, pairing.
2. Windows tray and panel.
3. Mac menu bar and dropdown.
4. Native notifications.
5. Presence, auto-clear, heart badge, animation, start at login.
6. Installers, tested on both machines.

## Not yet decided (default used unless changed)
| Question | Default |
|---|---|
| Start automatically at login? | Yes, with an off switch |
| Message history? | No, latest message only |
| Animation and heart badge count as core? | Yes |
| Windows 10 testing needs a Windows 10 machine or VM | Build for it, mark it untested |

## Status
Plan confirmed complete by Neel on 22 December 2026. The Mac is set up (`mac-setup.md`).

## Parity decisions (23 December 2026)
- Profile editing is in Settings (and first-run setup), never on the main screen.
- All wording is short and clear, for people who are not technical.
- The ID shown in Settings is called "Pairing ID" on both apps.
- Emoji: avatars are picked with each system's own emoji picker.
- Profile editor: one clickable avatar, a name field, and on the partner page two separate switches to use the name or emoji the partner chose.
- Motion and animation choices are native to each system. The WidBar widget is the Windows companion to the Mac menu bar.
- Start at login must work on both.
- Both apps must work in every pairing: Windows to Windows, Mac to Mac, and Windows to Mac.
