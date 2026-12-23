# Mac: fixes to match Windows (Neel's decisions, 23 December 2026)

For a Mac session. Change `macos/` only. No change to the message format or `windows/`.

| # | Fix | Where |
|---|---|---|
| 1 | No profile editing on the main screen: both avatars are plain, not buttons, and have no circle behind them. Editing stays in Settings and first-run setup. | `PairedView.swift` |
| 2 | Default avatar 😚 when none is chosen (it shows blank now). Windows keeps 😇. | storage / avatar views |
| 3 | "Clear partner message" becomes "Auto-clear". | `SettingsView.swift` |
| 4 | "No message yet." loses the period. | `PairedView.swift` |
| 5 | "Support ID" becomes "Pairing ID", on screen and in the saved log header. | `SettingsView.swift`, `Client.swift` |
| 6 | Check Start at login works (turn it on, log out and in). | |
| 7 | Emoji: try the system Character Viewer for choosing an avatar. Check the panel stays open and the chosen emoji arrives. Report before replacing the current grid. | `EmojiPickerView.swift` |

Not needed: an "Only the latest message is kept." notice (dropped), notifications, update check.

Afterwards, check with Neel: Mac to Mac and Windows to Mac pairing, sending both ways, unlink.

## Profile editor (approved on Windows, 23 December 2026)
Match the result, with Mac controls. See `docs/briefs/win-profile-page.md` for the layout.
- One avatar circle with a pencil; clicking it opens the system emoji picker (this settles item 7).
- "Name" field.
- Partner page only: "Use what your partner chose", with separate switches "Their name" and "Their emoji", each showing the value or "Not sent yet". Editing a field by hand turns only its switch off.
- Note: "Only you see these changes." (partner) or "Your partner sees this with your next message." (own).
- Save and Cancel as now.
