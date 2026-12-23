# Brief: Fluent components on the Windows side of `mockup/ui-v2/`

Touch only `mockup/ui-v2/`. Do not commit. You may not reach the CDN from your sandbox; rely on these facts, checked in a real browser:

- `import { setTheme } from 'https://unpkg.com/@fluentui/web-components@3.1.3/dist/web-components-all.min.js'` registers: fluent-button, fluent-switch, fluent-text-input, fluent-textarea, fluent-dropdown, fluent-listbox, fluent-option, fluent-dialog, fluent-dialog-body, fluent-menu, fluent-menu-list, fluent-menu-item.
- `import { webLightTheme, webDarkTheme } from 'https://esm.sh/@fluentui/tokens@1.0.0-alpha.22'`.
- `setTheme(theme, element)` scopes a theme to an element.

Tasks:
1. Use those elements for every matching control on the **Windows side only**, with v3 (not v2) attributes, slots and events. If unsure of an API, keep it simple. Theme follows the toolbar (System too) with pink as the brand colour (override the colorBrandBackground* and related tokens). 32px controls, 4px corners.
2. Keep every existing interaction working (Enter sends, code boxes, switches keep state, dialog, right-click menu).
3. Panel scrollbars: thin, transparent track, matching the theme (both sides; today's is a white bar in dark).
4. Mac avatar grid: "More…" must not wrap to its own row.

Report in under 8 lines. Syntax-check the JS.
