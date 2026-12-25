$ErrorActionPreference = 'Stop'
$created = $false
$mutex = [System.Threading.Mutex]::new($true, 'Local\LittleHeartsDeveloper-pair-expiry', [ref]$created)
if (-not $created) { $mutex.Dispose(); throw 'The pair-expiry profile is already running.' }
try {
    dotnet build (Join-Path $PSScriptRoot 'windows/LittleHearts/LittleHearts.csproj') -c Debug -p:LittleHeartsPublicIdentity=false
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $profile = Join-Path $env:LOCALAPPDATA 'LittleHeartsDeveloper/pair-expiry'
    if (Test-Path -LiteralPath $profile) {
        $backup = $profile + '-backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-ffff')
        Move-Item -LiteralPath $profile -Destination $backup
    }
} finally { $mutex.ReleaseMutex(); $mutex.Dispose() }
$exe = Join-Path $PSScriptRoot 'windows/LittleHearts/bin/Debug/net10.0-windows10.0.19041.0/win-x64/LittleHeartsDeveloper.exe'
$start = [System.Diagnostics.ProcessStartInfo]::new($exe)
$start.UseShellExecute = $false
$start.Environment['LITTLEHEARTS_PROFILE'] = 'pair-expiry'
$start.Environment['LITTLEHEARTS_TEST_NAME'] = 'Win@pair-expiry'
[System.Diagnostics.Process]::Start($start) | Out-Null
