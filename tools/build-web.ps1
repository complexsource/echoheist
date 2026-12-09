param([string]$UnityEditor = $env:UNITY_EDITOR, [switch]$Runner)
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
$target = if ($Runner) { 'Runner' } else { 'Web' }
$method = if ($Runner) { 'RunnerWeb' } else { 'Web' }
$log = "$root/Builds/unity-$target.log"
$out = "$root/Builds/$target"
New-Item -ItemType Directory -Force "$root/Builds" | Out-Null
$started = [DateTime]::UtcNow
$arguments = "-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget WebGL -executeMethod ShadowPartner.Editor.MobileBuild.$method -logFile `"$log`""
$editor = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$editor.WaitForExit()
if ($editor.ExitCode -ne 0) { throw "Unity exited with $($editor.ExitCode). Read $log." }
if (-not (Test-Path "$out/index.html") -or (Get-Item "$out/index.html").LastWriteTimeUtc -lt $started) {
    throw "Unity did not produce a fresh Web player. Read $log."
}
$page = Get-Content "$out/index.html" -Raw
$files = [regex]::Matches($page,"'Build/([^']+)'")
if ($files.Count -ne 4) { throw 'Expected one loader, framework, data file and WebAssembly module.' }
$required = if ($Runner) { @('runner.js','runner.css','runner.svg','game.webmanifest') } else { @('icon.png','game.webmanifest','.nojekyll') }
foreach ($file in $required + @($files | ForEach-Object { "Build/" + $_.Groups[1].Value })) {
    if (-not (Test-Path -LiteralPath "$out/$file" -PathType Leaf)) { throw "Web player is missing $file." }
}
Write-Output "Web player ready at $out"
