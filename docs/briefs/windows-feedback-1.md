# Windows feedback, stage 1: screens

Work only in `windows/`. Built-in WinUI 3 controls and styles first (Windows 11, Fluent); custom code only where nothing built in does it. The Mac views in `macos/Sources/CoupleApp/` are the layout reference (read only). Do not commit, launch, or touch `macos/`. Animations are stage 2; skip them here.

## Enter code
- Layout like the Mac screen: title and subtitle left aligned, code cells, then "Back" text button bottom left and "Connect" (accent) bottom right.
- This replaces the TitleBar back button on this page only (other pages keep it). While joining, Back cancels the join.
- Connect is disabled until all six characters are entered.
- Enter with six characters connects (same guards as the button).
- The caret in the active cell must blink like a system caret (use the system blink time; steady if blinking is off).
- Keep focus-on-arrival.

## Your code (create code)
- Keep the current look. Centre the bold code.
- Clock glyph before "Expires in …".
- Copy and refresh as outline-less (subtle) icon buttons, bottom left; Cancel bottom right. Keep tooltips and accessible names.

## Confirm pair
- "They don't match" and "Confirm pair" together at bottom right.

## Main screen (paired)
- No message from partner yet: show a "No message yet" bubble, as the Mac does.
- Compose field: one line by default, grows as the text needs, up to today's maximum. Keep current Enter / Shift+Enter behaviour.
- Settings button: no outline (subtle style).
- The message's dismiss button is hidden until the pointer is over the message (or it has keyboard focus), then fades in; fades out again. Use built-in transitions; respect reduced motion.

## Check
`dotnet build windows/LittleHearts/LittleHearts.csproj`. If the exe is locked by a running copy, say so; compile errors still matter.

## Report
A few lines: what changed, anything unsure.
