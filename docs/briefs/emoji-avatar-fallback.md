# Brief: Windows emoji avatar fallback

Read CLAUDE.md and docs/plan.md first.

## Request
If Windows cannot show an avatar emoji, show the app icon (the existing default avatar) instead. No warning or dialog.

## Scope
- Every place the Windows app draws an emoji as an avatar: own, partner, partner override; panel, settings, profile editor and picker preview, notifications (NotificationService renders its own image), tray or menu if any. Check windows/widbar too; apply there if it is cheap, otherwise say why not.
- "Cannot show" means it does not draw as one proper emoji: missing glyph box, ZWJ sequence that splits into several emoji, flag shown as two letters, unapplied skin tone shown as a separate swatch.
- Detect with DirectWrite through Win2D (already referenced) against Segoe UI Emoji. No hand-kept emoji list. Check Microsoft docs first. Note that Segoe UI Emoji may draw some valid ZWJ / skin-tone sequences from several overlaid glyphs, so a plain glyph count may be wrong; verify against real cases.
- One shared helper, cache results, reuse the existing default icon path. A settings subtitle that prints the emoji as text should not show a broken one either.
- Never change the stored, synced or edited value: display only. Saving a profile must not clear an unsupported emoji because the icon is showing.
- Do not change message text handling. Do not touch pairing code screen UI (another branch is editing it). Do not edit macos/.

## Test
Add a small test if practical. Verify on this machine with real DirectWrite that these are SUPPORTED: a plain emoji, a skin tone one, ZWJ (family, profession with skin tone, rainbow flag), keycap, heart with variation selector; and UNSUPPORTED: a country flag (e.g. US), a very new or unassigned emoji, a made-up ZWJ sequence.

## Also report, without changing
1. Can an unsupported emoji appear in message text on Windows, and what does it look like there?
2. From macos/ sources (read only): what does the Mac show for an avatar emoji it cannot draw?

## Rules
Do not commit, push or use screen control. Build with dotnet and run the existing tests. End with a short report: files changed, what was verified and how (actual results per emoji), and the two answers.

## Follow-up (second run)
The first run stopped at detection design and changed nothing. Work it out empirically:
1. Write a throwaway probe (net10.0-windows console, Microsoft.Graphics.Win2D, in a temp folder under the worktree, deleted at the end) that lays out each test string with CanvasTextLayout in "Segoe UI Emoji" (no wrapping) and, through a custom ICanvasTextRenderer, prints glyph indices, advances, cluster map, font family actually used, and layout width against a reference emoji.
2. Pick the simplest rule that separates the SUPPORTED and UNSUPPORTED lists (candidates: any glyph index 0, fallback to another font, total advance clearly over one reference emoji, flags staying as two glyphs). Then implement it in the app and add the fallback everywhere in scope.
If a case cannot be separated, ship the rule that never hides a supported emoji and say which unsupported case slips through.
Use `dotnet build --no-restore` if restore stalls in the sandbox.
