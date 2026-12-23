# Brief: finish `mockup/ui-v2/` to a high standard

Neel likes the flow ("a great start"). Your job: make each side convincingly native, fix two behaviour gaps, and leave nothing half-done. Read `docs/design-libraries.md` (use those libraries), `docs/plan.md`, and the current code. Rewrite freely in readable, small files; delete dead files (`style.css`). Touch only `mockup/ui-v2/`; do not commit. Keep every existing flow and Demo control working.

## Behaviour
1. **Partner status and server status are independent.** Show them as two separate things: a dot and "Online/Offline" by the partner's name, and a server line only when the server is offline. With the server offline, partner presence is "Unknown" (grey). Demo toggles stay separate and neither changes the other.
2. **Partner name.** After the emoji match, a "Name your partner" step (name + avatar, skippable, default "Partner"). Editable any time in Settings. Kept on that computer only, never sent. Used in the panel header and notification title. Max 24 characters; escape it.
3. Every state in the "Jump to state" list renders correctly, including the new one, Sending, Sent, Held, Update needed, Partner unlinked.

## Looks
- **Windows:** real Fluent v3 elements for every control (none are used today), pink brand tokens scoped to `.win`, SettingsCard rows with Fluent icons, ContentDialog, MenuFlyout, InfoBar, Windows 11 toast, full taskbar with SVG icons.
- **Mac:** `glassy-liquid` for buttons, switches, segmented control, menu; inset grouped settings, popover arrow, menu bar with SVG status icons on the right, macOS banner. Lucide icons. Size controls to macOS (about 28px), not iOS.
- Both themes readable everywhere. Nothing clipped or overlapping at 1600x900 and 1280x800.
- If a CDN import fails, plain controls must still work.

## Library facts (checked in a real browser; your sandbox may not reach the CDN)
- Fluent registers fluent-button, fluent-switch (`checked`), fluent-text-input, fluent-textarea, fluent-dropdown > fluent-listbox > fluent-option, fluent-dialog > fluent-dialog-body, fluent-menu-list > fluent-menu-item; `setTheme(theme, element)` scopes.
- glassy-liquid registers glass-surface, glass-scene, glass-button (`variant` glass|prominent|plain, `size` small|medium|large = 32/44/52px, `shape` capsule|circle|rounded; native `click`), glass-switch, glass-segmented, glass-menu, glass-menu-item, glass-search. Attributes are kebab-case; events include `change`, `input`, `select`, `toggle`. `appearance` is auto|light|dark. Full README: https://cdn.jsdelivr.net/npm/glassy-liquid@0.1/README.md

The page is served at http://localhost:8765. Verify in headless Chromium if you can (flag `--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill`). Report in under 12 lines, stating plainly what you could not verify.
