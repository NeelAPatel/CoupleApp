# Fixes to the last change (`windows/widbar/`, same rules as widbar-badge.md)

1. **Regression:** `CreateFlyoutContent` was deleted, with the message, timestamp, reply box, Send and Clear. Restore it exactly as in `git show HEAD:windows/widbar/WidBarWidget1.ExtensionApp/MainPlugin.cs`, with `FlyoutHeight` as before. The taskbar message text must use the same `message` field and update on Send and Clear.
2. The heart must be a Fluent System Icons heart (FluentIcons.WinUI icon source, filled), not a "♥" text glyph.
3. "Show message": the text must really trim with an ellipsis. A horizontal StackPanel never constrains it; use Grid columns (Auto, Auto, *).
4. Preview width: "Show message" = slider value. Other styles fit content: avatar only 56, avatar plus envelope 80. Call `Context?.RequestPreviewRefresh()` whenever the new-message state changes (flyout shown, test button, Clear, Send).

Build x64 Release. Do not commit, deploy or register. Add one line to the report.
