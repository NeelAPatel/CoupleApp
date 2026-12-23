# WidBar widget: fix Neel's test feedback

Work only in `windows/widbar/WidBarWidget1.ExtensionApp` (MainPlugin.cs, WidgetPreview.cs). Do not commit. Do not build (the sandbox blocks it; Claude builds).

## Facts
- SDK: WidBar.SDK 2.3.0 at `%USERPROFILE%\.nuget\packages\widbar.sdk\2.3.0` (xml docs beside the dll; you may reflect on or decompile the dll, read only).
- Host log: `%LOCALAPPDATA%\Packages\30113AndreaDelBello.WidBar-WidgetTaskbarsystem_2mj5svk4jk01m\LocalState\Logs\widbar.log`.
- XML docs say `PreviewLogicalWidth` is "re-read by the host after initialization and after every settings change". Settings are a draft: `SaveSettings` is pending until the user confirms.

## Faults (from Neel, on the installed build)
1. **Test new message** in settings shows nothing new on the taskbar widget.
2. When the widget is empty (read, avatar only) the taskbar slot stays at the full configured width; it should shrink to 56.
3. The settings **Live preview** card is badly laid out. Make it match WidBar's own: one card, "Live preview" (SemiBold) top-left, "{n} px wide" small secondary text top-right, and below them a full-width rounded preview box with the widget centred in it. No "A sample of your taskbar widget" line. Stock controls and theme brushes only.
4. **Width** card: only a NumberBox (remove the slider), wide enough that the value and the inline spin buttons never overlap (at least 140). Keep it the card after Viewing tier.

## For 1 and 2
Find the real cause before fixing: read how the SDK sends width and refresh to the host (what `RequestPreviewRefresh` carries, from both `IWidgetContext` and `IWidgetSettingsContext`, and whether `OnSettingsDraftChanged` fires right after and cancels the arrival by calling `Update()` with `arrival: false`). Also check whether the settings page runs on the same plugin instance and UI thread as the taskbar preview. If the host only resizes on a settings change, find a supported way to resize at runtime; if there is none, say so plainly and do not fake it.

Add a small diagnostic log (append to `Context.DataDirectory\widget.log`, state changes, widths and arrival start/finish/cancel only, never message text) so Claude can confirm the behaviour on the running widget.

## Report
Write `docs/briefs/widbar-feedback-1-report.md`: cause of 1 and 2 with evidence, what changed, what you could not check. Short bullets.
