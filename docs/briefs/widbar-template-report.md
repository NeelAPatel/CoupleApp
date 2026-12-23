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
