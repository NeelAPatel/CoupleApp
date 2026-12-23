# Build the widget and register it on this PC (Developer Mode on; no Store needed).
# A command-line build's loose layout lacks Public\plugin.json, so WidBar never sees it.
# Unpacking the built MSIX gives a complete layout to register.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1

# Stop the running widget so its files can be replaced.
Get-Process WidBarWidget1.ExtensionApp -ErrorAction SilentlyContinue | Stop-Process

& $msbuild 'WidBarWidget1 (Package)\WidBarWidget1 (Package).wapproj' -restore -t:Build `
    -p:Configuration=Release -p:Platform=x64 -p:AppxBundle=Never -v:quiet -nologo
if ($LASTEXITCODE) { throw 'Build failed.' }

$msix = Get-ChildItem 'WidBarWidget1 (Package)\AppPackages\*_x64_Test\*_x64.msix' |
    Sort-Object LastWriteTime | Select-Object -Last 1
$layout = Join-Path $PSScriptRoot 'WidBarWidget1 (Package)\bin\x64\Layout'

Get-AppxPackage LittleHearts.WidBarWidget | Remove-AppxPackage
if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
& $makeappx.FullName unpack /p $msix.FullName /d $layout /o | Out-Null
if ($LASTEXITCODE) { throw 'Unpack failed.' }
Add-AppxPackage -Register (Join-Path $layout 'AppxManifest.xml')
Get-AppxPackage LittleHearts.WidBarWidget | Select-Object Name, Version, Status
