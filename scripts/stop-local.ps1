$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$marker = Join-Path $root 'src/Shop.Api/obj/local-run/launcher.json'
if (!(Test-Path $marker)) { Write-Host 'No local launcher recorded.'; return }
$record = Get-Content $marker -Raw | ConvertFrom-Json
$stopped = $false
# Children are recorded too: Visual Studio may terminate the launcher before
# PowerShell's finally block runs. PID and start time must both match.
foreach ($entry in @($record) + @($record.Children)) {
    if (!$entry -or !$entry.Id -or $entry.Id -eq $PID) { continue }
    $process = Get-Process -Id $entry.Id -ErrorAction SilentlyContinue
    if ($process -and $process.StartTime.ToUniversalTime().Ticks -eq $entry.Started) {
        & taskkill.exe /PID $process.Id /T /F | Out-Null
        $stopped = $true
        $process.WaitForExit(5000) | Out-Null
    }
}
if ($stopped) { Write-Host 'Stopped the previous local project instance.' }
else { Write-Host 'No matching local project process is running.' }
