# -Relay builds a test installer that uses another relay. CI passes nothing and gets the live relay.
param([string]$Relay)
$ErrorActionPreference = 'Stop'
try {
    $version = (Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\VERSION') -Raw).Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid VERSION' }
    $dist = Join-Path $PSScriptRoot 'dist'
    $publish = Join-Path $dist 'publish'
    if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $publish | Out-Null
    & dotnet publish (Join-Path $PSScriptRoot 'LittleHearts\LittleHearts.csproj') -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -p:LittleHeartsRelease=true "-p:LittleHeartsRelay=$Relay" -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }

    function Find-Iscc {
        $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($command) { return $command.Source }
        foreach ($base in @(${env:ProgramFiles(x86)}, $env:ProgramFiles, (Join-Path $env:LOCALAPPDATA 'Programs'))) {
            if ($base) {
                $candidate = Join-Path $base 'Inno Setup 6\ISCC.exe'
                if (Test-Path -LiteralPath $candidate) { return $candidate }
            }
        }
        return $null
    }
    $iscc = Find-Iscc
    if (-not $iscc) {
        if (Get-Command winget -ErrorAction SilentlyContinue) {
            & winget install --id JRSoftware.InnoSetup --exact --silent --accept-package-agreements --accept-source-agreements
        } elseif (Get-Command choco -ErrorAction SilentlyContinue) {
            & choco install innosetup -y --no-progress
        } else { throw 'Inno Setup 6, winget and choco were not found' }
        if ($LASTEXITCODE -ne 0) { throw 'Inno Setup installation failed' }
        $iscc = Find-Iscc
        if (-not $iscc) { throw 'ISCC.exe not found after installation' }
    }
    & $iscc "/DAppVersion=$version" "/DPublishDir=$publish" (Join-Path $PSScriptRoot 'installer\LittleHearts.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
} catch {
    Write-Error $_
    exit 1
}
