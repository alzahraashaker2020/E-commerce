param([ValidatePattern('^[a-zA-Z0-9-]+$')][string]$Name='preview-20261116-01')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$directory=Join-Path $repo ('src/Shop.Api/obj/makani-demo/'+$Name)
foreach($entry in @(@{File='tunnel-process.json';Process='cloudflared'},@{File='api-process.json';Process='dotnet'})){
    $path=Join-Path $directory $entry.File
    if(!(Test-Path -LiteralPath $path)){continue}
    $record=Get-Content -LiteralPath $path -Raw|ConvertFrom-Json
    $process=Get-Process -Id $record.Id -ErrorAction SilentlyContinue
    if(!$process){continue}
    if($process.ProcessName -ne $entry.Process -or $process.StartTime.ToUniversalTime().Ticks -ne $record.Started){
        throw 'Recorded process identity changed; nothing else was stopped.'
    }
    Stop-Process -Id $process.Id
    Write-Output ('Stopped demo '+$entry.Process)
}
