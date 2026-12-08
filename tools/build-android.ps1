param([string]$UnityEditor = $env:UNITY_EDITOR, [switch]$Release)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (-not $UnityEditor) { $UnityEditor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe" }
if (-not (Test-Path $UnityEditor)) { throw "Unity $version is missing at $UnityEditor." }
$androidPlayer = Join-Path (Split-Path $UnityEditor -Parent) 'Data/PlaybackEngines/AndroidPlayer'
if (-not (Test-Path (Join-Path $androidPlayer 'UnityEditor.Android.Extensions.dll'))) {
    throw "Android Build Support is incomplete for Unity $version. Install the Android player module for this editor."
}
$out = "$root/Builds/Android"
New-Item -ItemType Directory -Force $out | Out-Null
$mode = if ($Release) { 'AndroidRelease' } else { 'AndroidDev' }
$artifact = if ($Release) { 'ReactorZero-release.aab' } else { 'ReactorZero-dev.apk' }
$artifactPath = Join-Path $out $artifact
$buildStarted = [DateTime]::UtcNow
$argsForUnity = "-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget Android -executeMethod ShadowPartner.Editor.MobileBuild.$mode -logFile `"$out/unity-$mode.log`""
$editorProcess = Start-Process -FilePath $UnityEditor -ArgumentList $argsForUnity -WindowStyle Hidden -PassThru
$editorProcess.WaitForExit()
if ($editorProcess.ExitCode -ne 0) { throw "Unity exited with $($editorProcess.ExitCode). Read $out/unity-$mode.log." }
if (-not (Test-Path $artifactPath) -or (Get-Item $artifactPath).LastWriteTimeUtc -lt $buildStarted) {
    throw "Unity did not produce a fresh $artifact. Read $out/unity-$mode.log."
}
Get-FileHash $artifactPath -Algorithm SHA256
