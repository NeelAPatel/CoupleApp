# Build the widget and register it on this PC (Developer Mode on; no Store needed).
# A command-line build's loose layout lacks Public\plugin.json, so WidBar never sees it.
# Unpacking the built MSIX gives a complete layout to register.
# -Pull fetches the latest commits for this branch first.
param([switch]$Pull)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if ($Pull) {
    git pull --ff-only
    if ($LASTEXITCODE) { throw 'Could not get the latest code. Nothing was reinstalled.' }
}
Write-Host ('Building ' + (git log -1 --format='%h %s'))
$publicIdentity = $env:LITTLEHEARTS_PUBLIC -eq '1'
$identityProperty = if ($publicIdentity) { 'true' } else { 'false' }
$packageIdentity = if ($publicIdentity) { 'LittleHearts.WidBarWidget' } else { 'LittleHeartsDeveloper.WidBarWidget' }
$processName = if ($publicIdentity) { 'WidBarWidget1.ExtensionApp' } else { 'LittleHeartsDeveloper.WidBar' }

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1

& $msbuild 'WidBarWidget1 (Package)\WidBarWidget1 (Package).wapproj' -restore -t:Build `
    -p:Configuration=Release -p:Platform=x64 -p:AppxBundle=Never "-p:LittleHeartsPublicIdentity=$identityProperty" -v:quiet -nologo
if ($LASTEXITCODE) { throw 'Build failed.' }

$msix = Get-ChildItem "WidBarWidget1 (Package)\AppPackages\*_x64_Test\${packageIdentity}_*_x64.msix" |
    Sort-Object LastWriteTime | Select-Object -Last 1
$layoutName = if ($publicIdentity) { 'Layout' } else { 'Layout.Developer' }
$layout = Join-Path $PSScriptRoot "WidBarWidget1 (Package)\bin\x64\$layoutName"

# Unpack first and swap last. WidBar disables a widget after 3 failures in a row,
# so the package must be missing for as short a time as possible.
$staging = "$layout.new"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
& $makeappx.FullName unpack /p $msix.FullName /d $staging /o | Out-Null
if ($LASTEXITCODE) { throw 'Unpack failed.' }

# Update in place. Removing the package also removes the widget from the WidBar layout.
$installed = Get-AppxPackage $packageIdentity
if ($installed -and $installed.InstallLocation -ne $layout) { $installed | Remove-AppxPackage }
# WidBar restarts a stopped widget after 2 seconds, so retry until the files are free.
for ($try = 1; ; $try++) {
    Get-Process $processName -ErrorAction SilentlyContinue | Stop-Process -Force
    robocopy $staging $layout /MIR /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -lt 8) { break }
    if ($try -ge 5) { throw 'Could not replace the widget files. Run widbar-update again.' }
}
Add-AppxPackage -Register (Join-Path $layout 'AppxManifest.xml') -ForceApplicationShutdown -ForceUpdateFromAnyVersion
Remove-Item $staging -Recurse -Force
Get-AppxPackage $packageIdentity | Select-Object Name, Version, Status
Write-Host 'Done. WidBar picks up the new build on its own.'
