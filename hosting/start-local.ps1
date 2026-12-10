# Start only the isolated Echo Heist MariaDB instance and its loopback server.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$at='http://127.0.0.1:18770'
function Test-EchoHeistHost {
    try { $result=Invoke-RestMethod "$at/health" -TimeoutSec 2; return ($result.game -eq 'Echo Heist' -and $result.rules -eq 6) }
    catch { return $false }
}
if (!(Test-EchoHeistHost)) {
    $dir=Join-Path $root 'Builds/Hosting17'
    $cfg=Join-Path $dir 'local.env'
    $entry=Join-Path $PSScriptRoot 'server.mjs'
    if (!(Test-Path $cfg) -or !(Test-Path "$dir/wasm/wwwroot/main.mjs") -or !(Test-Path "$PSScriptRoot/dist/admin.js")) {
        throw 'The local host is missing files. Follow hosting/README.md to prepare it.'
    }
    docker start echoheist-db-local | Out-Null
    if ($LASTEXITCODE) {throw 'Start Docker Desktop first and check the echoheist-db-local container.'}
    for($i=0;$i -lt 60;$i++) {
        docker exec echoheist-db-local healthcheck.sh --connect --innodb_initialized 2>$null | Out-Null
        if (!$LASTEXITCODE) {break}
        Start-Sleep -Seconds 1
    }
    if ($LASTEXITCODE) {throw 'The Echo Heist database did not start.'}
    $process=Start-Process -FilePath (Get-Command node.exe).Source -ArgumentList "--env-file=`"$cfg`" `"$entry`"" -WorkingDirectory $root -WindowStyle Hidden -PassThru -RedirectStandardError "$dir/start-error.log" -RedirectStandardOutput "$dir/start.log"
    $process.Id | Set-Content "$dir/server.pid" -Encoding ascii
    for($i=0;$i -lt 40;$i++) {
        if (Test-EchoHeistHost) {break}
        if ($process.HasExited) {throw 'Echo Heist could not start. See Builds/Hosting17/start-error.log.'}
        Start-Sleep -Seconds 1
    }
    if (!(Test-EchoHeistHost)) {throw 'The local host is still starting. See the log in Builds/Hosting17.'}
}
Write-Output "Game $at/"
Write-Output "Dashboard $at/admin/"
Write-Output "Private access key file $env:LOCALAPPDATA\EchoHeist\local-dashboard-key.txt"
