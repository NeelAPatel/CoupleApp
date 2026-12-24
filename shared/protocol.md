# Message format and pairing, version 1

The one contract between the Windows app, the Mac app and the relay. `testvectors.json` holds known inputs and outputs; both apps must reproduce every one.

## Transport
- One WebSocket to `wss://littlehearts-relay.neobuilds.workers.dev/ws` (local: `ws://127.0.0.1:8787/ws`).
- Every frame is a UTF-8 text frame holding one JSON object with a `type`, except the keepalive.
- Keepalive: send the text `ping` every 30 seconds; the relay answers `pong`. No `pong` for 60 seconds means the connection is dead: reconnect.
- Reconnect with delays of 1, 2, 4, 8, 16, then 30 seconds.
- "Server online" in the UI means: connected and, if paired, `ready` received.
- Unknown fields are ignored. An unknown `type` is ignored by apps.

## Encodings
- `base64` is standard base64 with padding.
- A public key is the 65-byte uncompressed point `04 || X || Y` on NIST P-256, sent as base64.
- `||` means byte concatenation. Strings in formulas are their UTF-8 bytes, with no terminator.

## Secrets each app holds
| Item | What | Sent to relay |
|---|---|---|
| private key | new P-256 key pair for each pairing | never |
| token | 32 random bytes, base64, new for each pairing | yes, to prove who is connecting |
| partner public key | received at pairing | already known to relay |

Store the private key and token with the operating system's protected storage (DPAPI on Windows, Keychain on Mac). The relay stores only `SHA-256(token)`.

## Crypto
`A` is the app that created the code, `B` the app that entered it. `pubA`, `pubB` are the 65-byte keys.

```
commitment = SHA-256(pubA)
shared     = ECDH P-256, the 32-byte X coordinate
salt       = SHA-256(pubA || pubB)
key        = HKDF-SHA256(ikm = shared, salt = salt, info = "couple-msg-v1", length = 32)
check      = SHA-256("couple-check-v1" || pubA || pubB)
emoji      = EMOJI[check[0] & 63], EMOJI[check[1] & 63], EMOJI[check[2] & 63], EMOJI[check[3] & 63]
```

Windows: `ECDiffieHellman.DeriveRawSecretAgreement`, `HKDF.DeriveKey`, `AesGcm`. Mac: CryptoKit `P256.KeyAgreement`, `hkdfDerivedSymmetricKey`, `AES.GCM`.

`EMOJI` is the list of 64 in `testvectors.json` (`emoji`), in that order.

### Sealing a message
```
plaintext = UTF-8 JSON {"text": "...", "sentAt": <Unix time in milliseconds>, "avatar": "<one emoji>", "name": "<sender name>"}
aad       = "couple-msg-v1" || sender public key || id
box       = base64( nonce(12, random) || AES-256-GCM ciphertext || tag(16) )
```
`id` is a new lowercase UUID for every message.

### Profile synchronization
The relay advertises support with `"profile":true` in `ready` and `pair.done`. Remember this only for the current connection. Send `{"type":"profile","box":B}` only after that capability is advertised, when paired and online, never during unlink or cancellation: on every `ready` after About you has been completed or skipped, and immediately when it is completed or skipped while online. Do not send immediately for later edits; those travel with the next message. A reconnect also resends the current profile and may therefore carry a later edit before the next message.

Seal UTF-8 JSON `{"sentAt":ms,"avatar":"...","name":"..."}` using the message key and AES-256-GCM, with `aad = "couple-profile-v1" || sender public key` and `box = base64(nonce(12) || ciphertext || tag(16))`. Avatar and name follow the message rules below, including omission and empty avatar. The relay accepts the same box limits as `send`, stores one separately per recipient, forwards immediately if online, and delivers it after `ready` and before a held message on every hello. There is no acknowledgement or sender reply. Profiles are deleted with the link.

On receipt while paired, silently discard invalid or undecryptable profiles. Persist the sender timestamp as `PartnerProfileAt` and apply valid name/avatar fields only when `sentAt >= PartnerProfileAt`. Apply the same timestamp rule to profile fields in an accepted message, while still displaying its text according to the ordinary message rules. Local partner overrides take precedence and are never altered by received profiles. Clear the timestamp with other partner data on unlink or reset.

### Sender avatar
`avatar` is the sender's own avatar: each person picks theirs, and it reaches the partner inside an encrypted profile or message; later changes arrive with the next message. It is optional.
- Send `"avatar":""` when no emoji is set. On receipt it clears the saved emoji. Older builds ignore this value while still showing the message.
- Otherwise valid: exactly one extended grapheme cluster, 1 to 64 UTF-8 bytes.
- Missing or invalid: ignore the field, keep the message, and keep the last valid avatar received (until then, a default). Never drop a message because of its avatar.
- Save the last valid one with the pairing, so clearing the message does not lose it. Delete it on unlink.
- A dropped message (see Paired session) does not change the avatar.

### Sender name
`name` is optional and is the sender's own name. Trim surrounding whitespace; the result must contain 1 to 24 extended grapheme clusters, at most 200 UTF-8 bytes, and no control characters (including before trimming).
- Send it with profiles and messages once set; later changes reach the partner with the next message.
- Missing, wrong-type or invalid: ignore the field, keep the message, and keep the last valid name received. Never drop a message because of its name.
- Save both names with the pairing, retain them when clearing messages, and delete them on unlink. A dropped or duplicate message does not change the received name.

### Text limits (check before sealing and after opening)
- 1 to 150 characters, counted as Unicode extended grapheme clusters (`StringInfo` text elements in C#, `String.count` in Swift).
- At most 2000 UTF-8 bytes.

## Pairing
Both apps must be connected. A code lasts 10 minutes, works once, and uses 6 characters from `ABCDEFGHJKMNPQRSTUVWXYZ23456789`. Show it as `XXX-XXX`; accept any case, with or without the hyphen and spaces. The code B joined with is the support ID. Apps save and show it; it grants no access after pairing.

| Step | Who | Sends | Relay answers |
|---|---|---|---|
| 1 | A | `{"type":"pair.create","v":1,"token":T,"commitment":C}` | to A: `{"type":"pair.code","code":"XXXXXX","expiresAt":ms}` |
| 2 | B | `{"type":"pair.join","v":1,"token":T,"code":"XXXXXX","publicKey":pubB}` | to A: `{"type":"pair.joined","publicKey":pubB}` |
| 3 | A | `{"type":"pair.reveal","publicKey":pubA}` | to B: `{"type":"pair.revealed","publicKey":pubA,"commitment":C}` |
| 4 | both | user compares the 4 emoji, then `{"type":"pair.confirm"}` | when both have confirmed, to both: `{"type":"pair.done","supportId":"XXXXXX"}` |

- **B must check `SHA-256(pubA) == commitment`** and send `pair.cancel` if not. This stops a tampering relay from searching for keys that give matching emoji.
- "They don't match" or closing the screen sends `{"type":"pair.cancel"}`. Either app cancelling, disconnecting or running past the expiry ends the attempt for both: the other receives `{"type":"pair.failed","reason":"cancelled"|"expired"}`. Discard the key and token.
- **Start over** (button on the confirm screen, both apps; stays enabled after the user has confirmed) and any unlink or cancel during pairing return both apps to the first screen. No new frames:
  - Not yet confirmed: send `pair.cancel` (if the send fails, carry on), then discard the key and token. The relay also ends the attempt when the socket closes.
  - Already confirmed (the link may already exist): return to the first screen at once, discard the keys, and save the token as a **cancel token**. Then drop the connection and reconnect. Do not send `pair.cancel`.
  - While a cancel token is saved, send `hello` with it on each connection, before anything else. On `ready`, send `unlink`. On `unlinked`, delete the cancel token. Keep "Create code" and "Enter code" disabled until then. Frames for the cancel token never change the screen or show an error.
  - An app that lost its connection while confirmed already sends `hello` on reconnect; `unlinked` returns it to the first screen.
- On `hello`, if there is no link but a pairing attempt still holds that token, the relay ends that attempt (the other app gets `pair.failed`, reason `cancelled`) and answers `unlinked`.
- Refresh: A sends `pair.create` again (a new key pair, token and commitment); the old code stops working at once. Do this when the user asks, and automatically when the code expires while the screen is open.
- A save: after receiving `pair.done`, store private key, token, partner key and role. If the connection drops after sending `pair.confirm` and before `pair.done`, keep them and send `hello`: `ready` means paired, `unlinked` means not.

## Paired session
After connecting, send `{"type":"hello","v":1,"token":T}`.

| Relay sends | Meaning |
|---|---|
| `{"type":"ready","partnerOnline":bool,"supportId":"XXXXXX"}` | signed in; apps show the support ID; any held message follows. Old links may omit it. |
| `{"type":"presence","partnerOnline":bool}` | the partner connected or disconnected |
| `{"type":"message","id":..,"box":..}` | a message from the partner |
| `{"type":"sent","id":..}` | the relay has stored your message |
| `{"type":"unlinked"}` | the link no longer exists: delete keys, token and messages |

| App sends | Rules |
|---|---|
| `{"type":"send","id":..,"box":..}` | `box` at most 4096 characters. Show "sent" only after `sent`; otherwise resend after reconnect |
| `{"type":"ack","id":..}` | after opening and saving a `message`; the relay then deletes it |
| `{"type":"unlink"}` | relay deletes the link and held message, tells both apps `unlinked` |

- A link is removed if either side has not used it for 30 days.
- The relay holds one message per recipient. A newer one replaces it.
- A held message is sent again on each `hello` until acked, so ignore an `id` already shown.
- Drop a message that fails to decrypt, breaks the text limits, or has a `sentAt` older than the one now shown. Still `ack` it.
- A second `hello` with the same token replaces the older connection, which is closed with code 4000. A replaced app does not reconnect by itself.
- Unlink while offline: delete the partner key, private key and messages at once, keep only the token, and send `hello` then `unlink` on the next connection. Delete the token after `unlinked`.

## Errors
`{"type":"error","code":C}`

| code | Meaning | App shows / does |
|---|---|---|
| `update_needed` | this `v` is not supported, or the two apps differ | "Update needed" |
| `bad_code` | wrong, used or expired code | "Code not valid" |
| `full` | the relay has reached its pair limit | "Server is full" |
| `bad_request` | malformed, too large or out of order | a bug; reconnect |

## Not in version 1
Delivery or read receipts, typing indicators, message history. Presence can stay "online" for a while after a partner's computer drops off without closing; tightening that belongs to the presence step.
