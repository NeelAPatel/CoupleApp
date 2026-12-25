# LITTLEHEARTS_PUBLIC=1 is set only for a release from main.
# Without that explicit opt-in, this builds Little Hearts Developer on the test relay.
param([string]$Relay, [switch]$UpdateTrial, [string]$Version, [string]$UpdateFeed, [string]$UpdatePublicKey)
$ErrorActionPreference = 'Stop'
try {
    $publicIdentity = $env:LITTLEHEARTS_PUBLIC -eq '1'
    if ($publicIdentity -and $UpdateTrial) { throw 'Public and update trial identities cannot be combined.' }
    $identityProperty = if ($publicIdentity) { 'true' } else { 'false' }
    $exeBaseName = if ($UpdateTrial) { 'LittleHeartsUpdateTrial' } elseif ($publicIdentity) { 'LittleHearts' } else { 'LittleHeartsDeveloper' }
    if (-not $Version) { $Version = (Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\VERSION') -Raw).Trim() }
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid VERSION' }
    $dist = Join-Path $PSScriptRoot 'dist'
    $publish = Join-Path $dist 'publish'
    if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $publish | Out-Null
    & dotnet publish (Join-Path $PSScriptRoot 'LittleHearts\LittleHearts.csproj') -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -p:LittleHeartsInstalledBuild=true "-p:LittleHeartsPublicIdentity=$identityProperty" "-p:LittleHeartsUpdateTrial=$($UpdateTrial.ToString().ToLowerInvariant())" "-p:Version=$Version" "-p:LittleHeartsRelay=$Relay" "-p:LittleHeartsUpdateFeed=$UpdateFeed" "-p:LittleHeartsUpdatePublicKey=$UpdatePublicKey" -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
    if (-not (Test-Path -LiteralPath (Join-Path $publish "$exeBaseName.exe"))) { throw "Publish did not produce $exeBaseName.exe for the selected identity." }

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
        throw 'Inno Setup 6 (ISCC.exe) is not installed; installer compilation was not run.'
    }
    $defines = @("/DAppVersion=$version", "/DPublishDir=$publish")
    if ($publicIdentity) { $defines += '/DLittleHeartsPublic' }
    if ($UpdateTrial) { $defines += '/DLittleHeartsUpdateTrial' }
    & $iscc @defines (Join-Path $PSScriptRoot 'installer\LittleHearts.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
} catch {
    Write-Error $_
    exit 1
}
