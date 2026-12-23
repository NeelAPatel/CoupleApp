# Unified polish plan (agreed with Neel, 2026-12-23)

Wins over `docs/ui-spec.md` and `docs/avatar-plan.md` where they differ. Background: `docs/briefs/polish-compare-report.md`.

## Batch 1: fixes and matching
| Item | Both apps do | Mac | Windows |
|---|---|---|---|
| Composer keys | Return sends, Shift+Return adds a line | check, fix | broken: handle in `PreviewKeyDown` |
| Composer text | Placeholder `Write a little note…`; 150 characters at most (cannot type past it); trim before send | trim | placeholder, cap |
| First run | `Little Hearts` / `A small note for someone you miss.`; `Enter code` left, `Create code` right and prominent; Settings button | done | change |
| Your code | `Share this one-time code with your partner.`; expiry; copy and refresh icons; no waiting line | done | change |
| Enter code | `Use the six-character code from your partner.`; `Back` left, `Connect` right; only `ABCDEFGHJKMNPQRSTUVWXYZ23456789`; square cells | done | change |
| After Confirm pair | Stay on the screen, show `Waiting for your partner…` with a spinner | change | done |
| Held / status | `Holding your message` with warning icon; `Sending`, `Sent`, `Couldn't send` | done | change |
| Partner time | Small clock icon | add | done |
| Presence | `Online` / `Away` | done | change |
| Notices | `Server offline` + `Pairing and messages resume when it reconnects.`; `Update needed` + `Update Little Hearts to connect.`; on every screen | done | `InfoBar` in the panel shell |
| Settings | Theme segmented; auto-clear `After 1 hour`, `After 8 hours`, `After 24 hours` | done | change |
| Unlink dialog | `Unlink partner?` / `This can't be undone. You'll need to pair again.`; Cancel left, `Unlink` right | done | wording (order is already right) |
| Right-click menu | `Open`, `Settings…`, `Quit Little Hearts` | done | change (Unlink stays in Settings) |

## Batch 2: your name and avatar
Each person sets only their own name and avatar; those are sent to the partner. How the partner looks can be changed on your screen only.

**Message format.** The encrypted plaintext gains an optional `name` beside `avatar`: `{"text", "sentAt", "avatar", "name"}`.
- `name`: trimmed, 1 to 24 grapheme clusters, at most 200 UTF-8 bytes, no control characters.
- Missing or invalid: ignore it, keep the message, keep the last valid one. Never drop a message for it.
- Saved with the pairing, deleted on unlink. Sent with every message once set. A change arrives with the next message.

**What is shown for the partner**
| | Order |
|---|---|
| Name | my local change, else the name they sent, else `Partner` |
| Avatar | my local change, else the avatar they sent, else a blank circle |

**Screens**
| Screen | Content |
|---|---|
| After pairing: `About you` | `Your partner sees this with your next message.`; large own avatar with overlaid pencil; name field, hint `Your name`; `Skip` left, `Continue` right |
| Main view | Overlaid pencil on the partner's avatar opens `Edit partner` |
| `Edit partner` | `Only you see this.`; avatar with pencil; name field, hint `Your partner's name`; `Use their name and avatar` removes my change; `Cancel` left, `Save` right |
| Settings, `You` | own avatar with pencil and name field |
| Emoji picker | same picker for both targets; larger preview |

## Neel's changes after trying it (2026-12-23)
- Confirm pair: both buttons together at the bottom right.
- About you: avatar centred; `Skip` beside `Continue` at the bottom right.

## Later (batch 3, not started)
New message slides down over the old one inside the bubble (fade with Reduce Motion), emoji search, time and status under each message.

## Not included
Notifications, syncing partner names/avatars for each other (back burner), accent colour, app icon.

## Who does what
The Mac thread does Mac work. The Windows thread does Windows work, including `shared/protocol.md` and test vectors. Each works on a branch off `dev` and merges into `dev`.
