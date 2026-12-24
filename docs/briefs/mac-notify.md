# Mac notifications: Codex brief

Work only in this worktree. Change only `macos/`, `docs/plan.md` and `docs/briefs/mac-notify-report.md`. Do not touch `windows/`. Do not commit. Follow CLAUDE.md. System APIs first (UserNotifications, SwiftUI, AppKit only where needed), no custom UI, no new dependencies, keep the change small.

Already proven on this Mac: an app signed with the local Apple Development certificate can get notification permission and deliver a UserNotifications notification (from a folder outside /tmp). Do not try to run or click the app; just build and test.

Extra rules to the spec below:
- Request authorization with [.alert, .sound] only when the user switches Notifications on (or presses the test button). Never at launch. If denied or it errors, show a short line by the switch saying macOS has notifications off.
- `UNUserNotificationCenter` crashes in a process without an app bundle (`swift test`, `swift run`). Guard so tests and unbundled runs still work.
- Set the delegate in applicationDidFinishLaunching; return banner/list/sound from willPresent so the test shows while Settings is open.
- Test button: its own identifier, sample text such as "Thinking of you", respects Sound and both Hide switches.
- Notify once per incoming message ID, only for partner messages; a restart must not notify again for an old one.
- Put the decisions (title, body, attach face or not, sound) in a small pure function with unit tests.
- Per-profile settings are stored the same way as the app's existing settings.
- Placeholder icon: a simple heart `.icns` made by `build-app.sh` (or checked in if small), with CFBundleIconFile set.
- If an existing "Full quiet" or message-text setting already exists, reuse it.

Run `cd macos && swift build --disable-sandbox` and `swift test --disable-sandbox` (use --cache-path/--build-path under macos/.cache as build-app.sh does), then `sh build-app.sh`. Write `docs/briefs/mac-notify-report.md`: what changed, build and test results, what is unchecked.

# Spec

Mac only. Don't touch Windows. Native UserNotifications, no custom UI.
Plan page: https://claude.ai/artifact/TxLaQGgaXYK4ZsHVQE9pLK

## First
Prove the signed/ad-hoc build from `macos/build-app.sh` can get notification permission on Neel's Mac.
If macOS refuses, stop and report. Don't buy or add anything paid.

## Behaviour
| Item | Rule |
|---|---|
| Default | Off. The menu bar stays the main way. |
| Permission | Asked only when Neel switches notifications on |
| Content | Title: partner's name as shown locally. Body: message. Read only: no reply box or action buttons |
| Partner's face | Emoji rendered to an image, as a UNNotificationAttachment thumbnail on the right. No communication-notification entitlement |
| Click | Opens the panel |
| New message | One notification only; a newer one replaces it. Once per message ID |
| Panel already open | None |
| Remove it | Panel opened, message cleared or auto-cleared, unlink |

## Settings: "Notifications" section, after "Messages"
| Control | Starts | Does |
|---|---|---|
| Notifications | Off | Turns popups on |
| Sound | On | Off = silent |
| Hide message | Off | Body says "New message" |
| Hide partner name | Off | Title says "Little Hearts", no face |
| Full quiet | Off | No popups or sound; menu bar shrinks to the avatar with a small heart for a new message (docs/plan.md). Greys out Sound and both Hide switches |
| Lock screen: "Open Mac settings" button | | Opens System Settings > Notifications (Neel hides lock-screen notifications there) |
| Send test notification | | Shows a sample notification on this Mac only, using the current switches. Nothing is sent to the partner. Shows even with Settings open. Disabled while Notifications or Full quiet make it pointless |

If macOS has notifications off for the app, say so next to the switch.

## Also
- Add a simple placeholder heart app icon (the app has none; notifications show it).
- Update docs/plan.md "Notifications": Mac off by default, Windows on by default (later, with a WidBar connect option), read only, Hide partner name.
