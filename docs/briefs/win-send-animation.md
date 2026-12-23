# Windows: send animation

Work only in this worktree. Read `CLAUDE.md` first. Small diff, native WinUI 3, Fluent only. Do not commit. Do not launch the app (Claude checks it; the user's copy may be running).

## What Neel asked
"Send message = some sort of connected animation morph." Source options: the text input control to the message bubble, or the exact text typed to the text of the bubble. The old timestamp and status fade out and are replaced by the new ones. Use Connected Animation in Direct mode for now, with Settings options for the animation type and the source element.

## History (find out why it failed before rebuilding)
`git show 825e4d3` removed the old version: `PrepareToAnimate("send", ComposerTextBox).TryStart(SentMessageText)` in `Views/PairedView.xaml.cs`. Neel saw the text speed up and fade out before reaching the bubble. Likely causes to check against Microsoft docs: default Gravity configuration (arc and crossfade); composer cleared in the same frame the snapshot was requested; the destination inside a `ScrollViewer` (clips) and inside a row that has its own `AddDeleteThemeTransition`/`RepositionThemeTransition`; the panel window resizing when the sent row first appears.

## Build
1. `ConnectedAnimation` with `Configuration` = `DirectConnectedAnimationConfiguration` by default, or `GravityConnectedAnimationConfiguration` / `BasicConnectedAnimationConfiguration` by setting.
2. Source setting:
   - **Typed text** (default): the characters as they sit in the composer morph to `SentMessageText`. `TextBox` exposes no text element, so if needed use a `TextBlock` overlaid exactly on the composer text, visible only for the handoff. Keep it minimal and say in the report that this is the one custom piece.
   - **Message box**: the composer `TextBox` morphs to `SentBubble` (the whole bubble).
3. The previous sent timestamp and status fade out and the new ones fade in, using built-in opacity transitions. Later status changes (Sending to Sent) need no extra animation.
4. It must work for the first ever send (no sent row yet) and for replacing an existing one, for Enter and the Send button, multi-line text, and rapid repeat sends. A failed send restores the composer text as now. No animation when Windows animations are off (`UISettings.AnimationsEnabled`). No flicker of the old or new text at the destination before the animation arrives.
5. Settings: two fields in `AppSettings` (`LittleHearts.Core/Preferences.cs`, local only, not the message format) with defaults Direct and Typed text; old saved settings must still load. In `SettingsWindow.xaml(.cs)`, two `toolkit:SettingsCard`s with `ComboBox`es under Appearance ("Send animation": Direct, Gravity, Basic; "Send animation starts from": Typed text, Message box), with FluentIcons Regular icons. Another branch is editing this window, so only add; do not reorder or restyle existing XAML or code.
6. Log one line per send through the app's existing logger (no message text): type, source, whether `TryStart` returned true, and on completion the elapsed ms. That is how this gets verified.

## Check
`dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64` and `dotnet test windows/LittleHearts.Core.Tests`. If restore is blocked by the sandbox, say so.

## Report
Write `docs/briefs/win-send-animation-report.md`, short, tables or bullets: why the old one failed (evidence vs guess), files changed, build/test results, anything custom, what you could not verify.
