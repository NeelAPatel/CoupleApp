# Proposed layout for the real app

Two native apps and a relay server. No shared app code: both apps follow one written message format and pass the same test cases. Nothing below `windows/`, `macos/`, `server/` or `shared/` exists yet.

```
LittleHearts/
├─ windows/     C# + WinUI 3: tray icon, panel, notifications, installer
├─ macos/       Swift + AppKit: menu bar item, dropdown, notifications, installer
├─ server/      relay on Cloudflare: pairing codes, one undelivered message per person
├─ shared/      message format and test cases used by all three
├─ mockup/      throwaway clickable mockup
└─ docs/
```

Design rule: native controls and notifications, following Apple's Human Interface Guidelines on macOS and Microsoft's Fluent / WinUI 3 guidance on Windows. No themes or other decoration until the core product is complete.
