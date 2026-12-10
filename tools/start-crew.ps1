# Dedicated to the loopback version. Does not open the firewall or publish anything.
[CmdletBinding()]
param([switch]$Rebuild)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$release = Join-Path $root 'Builds/EchoHeist-1.6.0'
$server = Join-Path $release 'Server'
$web = Join-Path $release 'Web'
$crewUrl = 'http://127.0.0.1:8788/'
$running = $null
try { $running = Invoke-RestMethod -Uri ($crewUrl + 'health') -TimeoutSec 2 } catch { }
if ($running.version -eq '1.6.0' -and $running.game -eq 'Echo Heist') {
    if ($Rebuild) { throw 'Close the existing Crew server before rebuilding.' }
    Write-Output "Echo Heist is already running at $crewUrl"
    return
}
if (!(Test-Path -LiteralPath "$web/index.html")) { $web = Join-Path $root 'Builds/EchoWeb' }
if (!(Test-Path -LiteralPath "$web/index.html") -or !(Select-String "productVersion:'1.6.0'" "$web/index.html" -Quiet)) {
    throw 'Build the Unity WebGL game first using tools/build-echo.ps1 WebGL.'
}
foreach ($file in 'runner.js','runner.css','maskable.png','offline.js') {
    if (!(Test-Path -LiteralPath "$web/$file")) { throw "Missing web file $file" }
}
if ($Rebuild -or !(Test-Path -LiteralPath "$server/Echo.Online.dll")) {
    dotnet publish "$root/service/Echo.Online.csproj" -c CrewLocal -o $server --nologo
    if ($LASTEXITCODE) { throw 'Could not build the Crew service.' }
}
$env:ECHO_LISTEN = $crewUrl.TrimEnd('/')
$env:ECHO_ORIGIN = $env:ECHO_LISTEN
$env:ECHO_WEB = $web
$env:ECHO_DATA = Join-Path $root 'Builds/CrewData'
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:Logging__LogLevel__Default = 'Warning'
Set-Location -LiteralPath $server
Write-Output "Echo Heist 1.6.0   $crewUrl"
Write-Output "PC only. Keep this window open. Press Ctrl+C to stop."
dotnet Echo.Online.dll
if ($LASTEXITCODE) { throw 'Crew server exited. Check that port 8788 is free.' }
