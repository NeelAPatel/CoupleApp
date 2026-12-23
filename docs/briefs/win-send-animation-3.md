# Send animation: message box entrance and old bubble exit

Neel tried the build and prefers Direct with Message box. Two bugs in `windows/LittleHearts/Views/PairedView.xaml(.cs)`:
1. After the flight, the composer TextBox just pops back. It should fade and slide in from the bottom.
2. The previous sent bubble just vanishes. It should visibly leave before the new one arrives.

Use built-in WinUI theme animations only (no hand-made composition or keyframes). The elements stay in the tree, so theme *transitions* such as `EntranceThemeTransition` will not replay by themselves; prefer Storyboard theme animations (`PopInThemeAnimation` with `FromVerticalOffset`, `FadeInThemeAnimation`, `PopOutThemeAnimation` / `FadeOutThemeAnimation`). If a real transition by remove/re-add is cleaner, that is fine, but keep the TextBox's focus and any text typed meanwhile. Docs: https://learn.microsoft.com/en-us/windows/apps/develop/motion/xaml-animation#animations-available-in-the-library and WinUI Gallery `Samples/ThemeTransition`.

- The composer's entrance applies when the flight used it as the source (Message box). Start it early enough that there is no empty gap or pop; the box must be typeable right away.
- The old bubble exit replaces the separate timestamp/status fade when a previous bubble exists (the whole bubble leaves, with its old text, time and status). Keep the total wait before the flight short (about 150 ms) and do not wait between `PrepareToAnimate` and `TryStart`.
- Reset every opacity/transform after each run (stop storyboards), including on failure, rapid repeat sends and when Windows animations are off (then no animation at all).
- Make `SendAnimationSource.MessageBox` the default in `LittleHearts.Core/Preferences.cs`, and list "Message box" first only if that needs no enum reorder (do not reorder the enum).

Build (`dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64`; if files are locked by the running app, add `-o` to a temp folder in the worktree and delete it after) and run `dotnet test windows/LittleHearts.Core.Tests`. Do not commit or launch the app. Append a short "Round 3" section to docs/briefs/win-send-animation-report.md.
