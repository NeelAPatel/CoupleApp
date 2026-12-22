# Proposed layout for the real app

One shared core, one folder per operating system, and a separate installer for each. Nothing below `app/`, `server/` or `shared/` exists yet.

```
CoupleApp/
├─ app/                        desktop app (Tauri 2)
│  ├─ src/                     shared UI
│  │  ├─ panel/                message, composer
│  │  ├─ pairing/              create code, enter code, unlink
│  │  ├─ settings/             avatar, auto-clear timer, notifications on/off
│  │  └─ lib/
│  └─ src-tauri/
│     ├─ src/
│     │  ├─ main.rs
│     │  ├─ core/              shared: relay client, saved state, auto-clear
│     │  ├─ macos/             menu bar item, macOS notifications
│     │  └─ windows/           tray icon and badge, popup, Windows 10/11 notifications
│     ├─ icons/
│     ├─ tauri.conf.json       shared settings
│     ├─ tauri.macos.conf.json   macOS installer (.dmg)
│     └─ tauri.windows.conf.json Windows installer (.exe)
├─ server/                     relay: pairing codes, one undelivered message per person
├─ shared/                     message format used by app and server
├─ mockup/                     throwaway clickable mockup
└─ docs/
```

Design rule: native controls and notifications, following Apple's Human Interface Guidelines on macOS and Microsoft's Fluent / WinUI 3 guidance on Windows. No themes or other decoration until the core product is complete.
