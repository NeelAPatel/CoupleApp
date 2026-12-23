# Brief: fixes to `mockup/ui-v2/`

Same rules as `ui-mockup.md`. Touch only `mockup/ui-v2/`. Do not commit.

1. **Windows side must use real `@fluentui/web-components` v3 from a CDN, pinned version** (buttons, switches, text inputs, dropdown, dialog, menu) with `setTheme` following the toolbar theme (System too) and the app pink as the brand colour. Scope the theme to the Windows side so the Mac side is unaffected. Check the current bundle's URL and element names against the package before using them. Size them like WinUI 3 (32px controls, 4px corners).
2. Settings is taller than the desktop strip and gets clipped on both sides. Keep each desktop a fixed height and make the panel body scroll, with the header/Back fixed.
3. The "More…" avatar button is unstyled. Make it a normal tile in the emoji grid.
4. Centre the gear in its button; use an SVG gear.
5. Enter code has two Back buttons; keep the header one.
6. Page title is "Little Hearts", not "Couple".
7. Windows taskbar and Mac menu bar glyphs show missing-glyph boxes; use inline SVG.

The page is served at http://localhost:8765. Report in under 12 lines, including whether the Fluent components actually rendered.
