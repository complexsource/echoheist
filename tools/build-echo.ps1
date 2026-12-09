param(
    [ValidateSet('Android','iOS','WebGL')][string]$Platform='WebGL',
    [string]$UnityEditor=$env:UNITY_EDITOR
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$version=((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (!$UnityEditor) {
    $UnityEditor="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe"
    $local="$env:LOCALAPPDATA/ReactorZero/Unity/$version/Editor/Unity.exe"
    if (Test-Path $local) { $UnityEditor=$local }
}
if ($Platform -eq 'WebGL') {
    & "$PSScriptRoot/build-web.ps1" -Runner -UnityEditor $UnityEditor
    return
}
$dest="$root/Builds/EchoHeist/$Platform"
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$log="$dest/unity.log"
$entry=if ($Platform -eq 'Android') { 'EchoAndroid' } else { 'EchoIos' }
$artifact=if ($Platform -eq 'Android') { "$dest/EchoHeist.apk" } else { "$dest/Xcode/Unity-iPhone.xcodeproj/project.pbxproj" }
$started=[datetime]::UtcNow
$arguments="-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget $Platform -executeMethod ShadowPartner.Editor.MobileBuild.$entry -logFile `"$log`""
$p=Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$p.WaitForExit()
if ($p.ExitCode -ne 0 -or !(Test-Path $artifact) -or (Get-Item $artifact).LastWriteTimeUtc -lt $started) {
    throw "No fresh $Platform output. See $log"
}
if ($Platform -eq 'iOS') {
    tar.exe -czf "$dest/EchoHeist-Xcode.tgz" -C $dest Xcode
    if ($LASTEXITCODE) { throw 'Unable to package Xcode export.' }
    Get-FileHash "$dest/EchoHeist-Xcode.tgz"
} else { Get-FileHash $artifact }
