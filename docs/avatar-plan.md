# Avatars and nickname: flow plan (draft, not yet approved)

Locked (2026-12-23): the round pencil overlaid on the avatar's bottom-right corner, on both platforms; Mac and Windows get it at the same time. The flow below still has open questions.

Planning only; no app code yet. Mockup: `mockup/ui-v2/avatars.html`.

## Rule
Each person has two avatar choices and one nickname:

| Choice | Who sees it | Default |
|---|---|---|
| Partner's avatar (my pick for them) | both, unless they override it | 🐻 |
| My avatar (my own override) | both | off: I use my partner's pick |
| Nickname for partner | only me, never sent | "Partner" |

A person's avatar, on both screens = **their own choice, else their partner's pick, else 🐻.**
"Use Sam's pick" removes my override and goes back to whatever Sam chose.

Until a pick or override has arrived from the partner, each screen shows what it knows locally.

## Screens (same on both apps)
- **After pairing:** you and your partner side by side. Nickname field, partner avatar, your avatar (optional). Continue / Skip.
- **Settings > Partner:** the same side-by-side block. Avatar above, name below, names wrap to two or more lines, columns stay equal so the avatars move to fit. Caption under each says whose choice is showing.
- **Avatar picker:** the existing grid. When editing your own, a first row "Use Sam's pick 🦊".
- **Notice:** a row at the top of Settings > Partner and a dot on the Settings button. No system notification.
  - "Sam chose their own avatar: 🐱"
  - "Sam went back to your pick"
  - "Sam picked 🦊 for you"
  Only the latest is kept. It clears when Settings is closed.

## Protocol change (shared/protocol.md)
Replace the `avatar` field inside the encrypted message with:

```
"profile": { "mine": "🐱", "yours": "🦊" }
```
- `mine`: the sender's own override. `yours`: the sender's pick for the recipient. Each is optional; absent means not set.
- No `profile`: keep the saved values. A `profile` present: replace both.
- Each value follows today's avatar rule. If either is invalid, ignore the whole profile and keep the message.
- A dropped message changes nothing. Saved with the pairing; deleted on unlink.
- Old `avatar` field: no longer read or sent (nothing has been released).

The relay does not change. Both fields are inside the sealed box, so the operator cannot read them. The nickname never leaves the computer.

**Limit:** a change reaches the partner with your next message, not at once. Sending it at once needs a new relay frame and a second held slot, so it is left out for now.

## Build order (after approval)
1. Protocol text and test vectors (Windows).
2. Windows core and UI.
3. Mac core and UI, against the same vectors.

## Open questions
1. Is "your own choice beats your partner's pick, on both screens" the intended override?
2. Changes arrive with the next message (proposed), or at once (needs a relay change)?
3. Nickname private to you (proposed), or visible to the partner?
4. Partner block side by side (proposed) or stacked?
