# WidBar template report

- Added `windows/widbar/`: the standalone template, its MIT license, package assets and a dummy Little Hearts widget. Template package names and artwork are retained; the visible name and widget ID are Little Hearts.
- Libraries: WidBar SDK 2.3.0, Windows App SDK 2.6.4, Windows SDK BuildTools 10.0.28000.2957 (template versions); FluentIcons.WinUI 2.2.345 (same as app).
- Custom UI: a small code-built layout joins the avatar, envelope, message and buttons; stock WinUI controls provide the actual controls. Filled versus regular envelope indicates a new message. Data is in memory only.
- Motion: stock control motion and WidBar's flyout slide; no custom animation. WidBar documents its flyout slide but gives no additional widget motion guidance. No connected animation: WidBar uses a separate flyout window; Microsoft's [connected animation guidance](https://learn.microsoft.com/en-us/windows/apps/develop/motion/connected-animation) describes transitions between views, and [window guidance](https://learn.microsoft.com/en-us/windows/apps/develop/ui/multiple-windows) describes separate XAML roots. Cross-window operation is not established. The system animation-off setting and WidBar's slide have not been tested.
- Build: **x64 Release builds** and is registered on the PC (checked outside the sandbox). One warning (NU1701, FluentIcons in the packaging project). Debug builds need the Debug VCLibs framework, so use Release.
- Not seen running in WidBar yet.

From `windows/widbar` in a Visual Studio developer PowerShell:

```powershell
$project = 'WidBarWidget1 (Package)\WidBarWidget1 (Package).wapproj'
msbuild $project -t:Restore -p:Configuration=Release -p:Platform=x64
msbuild $project -t:Build -p:Configuration=Release -p:Platform=x64 -p:AppxBundle=Never
Add-AppxPackage -Register 'WidBarWidget1 (Package)\bin\x64\Release\AppxManifest.xml'
Get-AppxPackage -Name 'LittleHearts.WidBarWidget' | Remove-AppxPackage
```

- Untested: package registration and discovery, preview at both heights, flyout, controls, light/dark and system accent, motion and animation-off behavior. Commands follow the template; the resulting layout path needs confirmation after a successful build.

**To build and install for testing (no Store):** run `windows/widbar/deploy.ps1`, then press Refresh on WidBar's Layout page. The manual `-Register` commands above miss `Public\plugin.json` on a command-line build, so WidBar does not see the widget.

## WidBar taskbar badge, spacing and settings

- Reworked the preview into a centered, evenly padded avatar row with a heart `InfoBadge` over the avatar; added message, envelope and heart-only style behavior plus a 120–320 logical pixel width setting (default 188) for Show message.
- Added live settings draft application, Cancel restoration through the SDK callback, a test-new-message button, and clearing the new state when the flyout opens.
- Motion uses a repeating WinUI scale storyboard and checks Windows animation effects. It stops when the preview is hidden and resumes when visible.
- Custom UI: only the small avatar and its badge overlay are composed in code; stock WinUI `InfoBadge`, radio buttons, slider and button are used. The badge uses a filled Fluent System Icons heart.
- Not tested: visual fit at 48px and 26px taskbar heights, runtime settings interaction/Cancel, animation effects off, and live WidBar behavior. Build status is recorded after the x64 Release build attempt.
- Build: x64 Release package build completed. It emitted the existing NU1701 FluentIcons.WinUI compatibility warning; no compiler errors or new warnings were reported.

- Restored the message, timestamp and reply flyout, tied taskbar text to its message state, fixed ellipsis layout and content-sized widths, and refreshed previews on message-state changes; x64 Release build was blocked by a sandbox access-denied error writing an XAML intermediate, and the retry approval request was rejected.

- Updated the WidBar settings page to use CommunityToolkit `SettingsCard` rows, Fluent System Icons, a live sample/width preview, a layout ComboBox, synchronized slider and NumberBox, and the test-message action. Width is dimmed and disabled outside Show message.
- Added CommunityToolkit.WinUI.Controls.SettingsControls 8.3.261208, matching the version used by `windows/LittleHearts`.
- x64 Release `msbuild` was attempted using the build command from `deploy.ps1` without running its registration steps. Restore emitted NU1900/NU1701 warnings, then failed because access to an XAML/NuGet intermediate `.tmp` file was denied by the sandbox.

- Replaced the old badge styles with a shared native preview for Show message, Icon only and None, plus hide-after-reading and alternating dummy messages. Custom UI is the avatar/heart overlay and Composition-based reveal, pulse and scrolling.
- Motion and the settings/taskbar lifecycle require verification in WidBar; no package was deployed or registered in this run.
- Release package build was blocked by sandbox access denial in the XAML compiler; an escalation request was rejected. A separate compile attempt was also blocked writing intermediates, so C# compilation remains unverified.
