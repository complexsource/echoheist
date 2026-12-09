param([string]$UnityEditor = $env:UNITY_EDITOR)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (-not $UnityEditor) {
    $UnityEditor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe"
    $local = "$env:LOCALAPPDATA/ReactorZero/Unity/$version/Editor/Unity.exe"
    if (Test-Path (Join-Path (Split-Path $local) 'Data/PlaybackEngines/WebGLSupport')) { $UnityEditor = $local }
}
$module = Join-Path (Split-Path $UnityEditor) 'Data/PlaybackEngines/WebGLSupport/UnityEditor.WebGL.Extensions.dll'
if (-not (Test-Path $UnityEditor) -or -not (Test-Path $module)) {
    throw "Install Unity $version with Web Build Support or supply -UnityEditor."
}
$log = "$root/Builds/unity-web.log"
$out = "$root/Builds/Web"
New-Item -ItemType Directory -Force "$root/Builds" | Out-Null
$started = [DateTime]::UtcNow
$arguments = "-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget WebGL -executeMethod ShadowPartner.Editor.MobileBuild.Web -logFile `"$log`""
$editor = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$editor.WaitForExit()
if ($editor.ExitCode -ne 0) { throw "Unity exited with $($editor.ExitCode). Read $log." }
if (-not (Test-Path "$out/index.html") -or (Get-Item "$out/index.html").LastWriteTimeUtc -lt $started) {
    throw "Unity did not produce a fresh Web player. Read $log."
}
$page = Get-Content "$out/index.html" -Raw
$files = [regex]::Matches($page,"'Build/([^']+)'")
if ($files.Count -ne 4) { throw 'Expected one loader, framework, data file and WebAssembly module.' }
foreach ($file in @('icon.png','game.webmanifest','.nojekyll') + @($files | ForEach-Object { "Build/" + $_.Groups[1].Value })) {
    if (-not (Test-Path -LiteralPath "$out/$file" -PathType Leaf)) { throw "Web player is missing $file." }
}
Write-Output "Web player ready at $out"
