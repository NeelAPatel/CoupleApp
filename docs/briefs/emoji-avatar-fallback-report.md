# Report: Windows emoji avatar fallback

- `windows/LittleHearts/AvatarEmoji.cs` shapes the avatar with DirectWrite (Win2D, Segoe UI Emoji). It falls back to the app icon on a missing glyph or more than one advancing cluster. Display only; stored and synced values are unchanged.
- Used by the panel avatars, Settings, the profile editor and picker preview, and notifications.
- It is a heuristic for sequences outside the tested set.
- Tests: `windows/LittleHearts.Avatar.Tests` 14 passed; core tests 50 passed, 10 skipped (relay); app build 0 warnings.
- Message text is unchanged: it goes straight to a `TextBlock`, so unsupported emoji can show as split characters or a missing-glyph box (read from source, not seen).
- Mac (read from source): a non-empty avatar is drawn as text, with no unsupported-emoji fallback.
- WidBar draws a fixed bear, not the synced avatar, so it is unchanged.
