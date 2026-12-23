# Height spike report

Run from the repository root in PowerShell:

```powershell
dotnet run --project spikes/height/HeightSpike.csproj -p:Platform=x64 -- --mode 1
```

Use the controls window to change modes. `--mode 1` through `--mode 4` selects the starting mode. Slow motion uses a 1,000 ms duration for the custom timing and resize code.

- **Mode 1 — Today:** WinUI provides `Frame`, page layout and `AppWindow`. Custom code queues the fit after navigation/layout, measures the page, and applies DPI and minimum-size rules. It uses the primary taskbar work area and edge for the initial bottom-right placement, then preserves the bottom edge while fitting. A manual resize suppresses later automatic fits, as in the app.
- **Mode 2 — One timed snap:** WinUI provides the page transition and window sizing. The destination is measured first. Growth happens before navigation; shrink happens after the destination page loads and a 250 ms (1,000 ms in slow motion) wait. `Frame` does not expose a transition-completed event here, so this wait is the custom timing fallback. Search and About changes update the pending target; other same-page size changes fit immediately.
- **Mode 3 — Animated panel:** A custom `SystemBackdrop` gives the borderless, fixed-height host a transparent composition brush. A `SystemBackdropElement` with Desktop Acrylic sits behind the title and frame in the rounded inner panel. Custom render-frame code updates panel height and `SetWindowRgn` together; the physical-pixel region excludes the area above the panel, where clicks are intended to pass to the app below. Deactivation hides the panel and changing modes shows it again. The host has no separate panel shadow; the OS shadow is subject to the window region. Live click-through and shadow appearance were not observed.
- **Mode 4 — Animated real window:** WinUI provides `CompositionTarget.Rendering`, `Frame` and `AppWindow`. Before navigation, custom code measures and fixes the destination page body and bottom-aligns its chrome. It then changes only the real window height on rendered frames, preserving the bottom edge. The custom easing duration is 250 ms (1,000 ms in slow motion); disabled Windows animation effects make it immediate.

Navigation and same-page content changes retarget from the current panel or window height. Changing modes resets to Main and reopens the panel.

Build: `dotnet build spikes/height/HeightSpike.csproj -p:Platform=x64 --no-restore` succeeded with 0 errors. NuGet emitted `NU1900` because vulnerability data could not be reached.

Runtime check: not completed. The native UI bridge reported that its pipe was unavailable, and the elevated launch request failed before starting the executable. No spike process was left running, so process lifetime and live backdrop, click-through and shadow behavior remain unverified.
