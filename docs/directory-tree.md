# Proposed layout for the real app

One Tauri 2 codebase for Mac and Windows, plus a small relay server. Nothing below `app/`, `server/` or `shared/` exists yet.

```
CoupleApp/
├─ app/                        desktop app (Tauri 2)
│  ├─ src/                     UI, shared by both platforms
│  │  ├─ panel/                Mac dropdown / Windows popup (message, composer)
│  │  ├─ toast/                Windows new-message popup
│  │  ├─ pairing/              create code, enter code, unlink
│  │  ├─ settings/             avatar, auto-clear timer
│  │  ├─ themes/               default.css now, room for more themes and accessories
│  │  └─ lib/                  character counting, time formatting
│  └─ src-tauri/
│     ├─ src/
│     │  ├─ main.rs
│     │  ├─ tray/
│     │  │  ├─ mod.rs          shared tray behaviour
│     │  │  ├─ macos.rs        avatar + text in the menu bar, frame animation
│     │  │  └─ windows.rs      tray icon, 24h heart badge, popup placement
│     │  ├─ relay_client.rs    connection, auto-reconnect
│     │  ├─ store.rs           pairing, last message, settings (survives restart)
│     │  └─ expiry.rs          auto-clear timer
│     ├─ icons/                tray icons, badge, animation frames
│     └─ tauri.conf.json
├─ server/                     relay
│  ├─ src/
│  │  ├─ index.ts              WebSocket entry
│  │  ├─ pairing.ts            one-time codes, one partner only
│  │  └─ mailbox.ts            holds one undelivered message per person
│  └─ test/
├─ shared/
│  └─ protocol.ts              message types used by app and server
├─ mockup/                     throwaway clickable mockup (this step)
└─ docs/
   ├─ briefs/                  Codex task briefs and reports
   └─ directory-tree.md
```
