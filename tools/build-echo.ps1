param(
    [ValidateSet('Android','AndroidBundle','AndroidRelease','iOS','WebGL')][string]$Platform='WebGL',
    [string]$UnityEditor=$env:UNITY_EDITOR,
    [switch]$VerifyBundleOnly
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$version=((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (!$UnityEditor) {
    $UnityEditor="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe"
    $local="$env:LOCALAPPDATA/ReactorZero/Unity/$version/Editor/Unity.exe"
    if (Test-Path $local) { $UnityEditor=$local }
}
if ($VerifyBundleOnly -and $Platform -notin 'AndroidBundle','AndroidRelease') {
    throw 'Choose AndroidBundle or AndroidRelease to verify an existing bundle.'
}
if ($Platform -eq 'WebGL') {
    & "$PSScriptRoot/build-web.ps1" -Runner -UnityEditor $UnityEditor
    return
}
if ($Platform -eq 'AndroidRelease' -and !$VerifyBundleOnly) {
    foreach ($name in 'ECHO_ANDROID_KEYSTORE','ECHO_ANDROID_ALIAS','ECHO_ANDROID_STORE_PASSWORD','ECHO_ANDROID_KEY_PASSWORD') {
        if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($name))) { throw "Set $name in the signing environment." }
    }
    if (!(Test-Path -LiteralPath $env:ECHO_ANDROID_KEYSTORE -PathType Leaf)) { throw 'Missing upload keystore.' }
}
$dest="$root/Builds/EchoHeist/$Platform"
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$log="$dest/unity.log"
$target=if ($Platform -eq 'iOS') { 'iOS' } else { 'Android' }
switch ($Platform) {
    'Android'        { $entry='EchoAndroid'; $artifact="$dest/EchoHeist.apk" }
    'AndroidBundle'  { $entry='EchoTestBundle'; $artifact="$dest/EchoHeist-test.aab" }
    'AndroidRelease' { $entry='EchoStoreBundle'; $artifact="$dest/EchoHeist-release.aab" }
    'iOS'            { $entry='EchoIos'; $artifact="$dest/Xcode/Unity-iPhone.xcodeproj/project.pbxproj" }
}
if (!$VerifyBundleOnly) {
    $started=[datetime]::UtcNow
    $arguments="-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget $target -executeMethod ShadowPartner.Editor.MobileBuild.$entry -logFile `"$log`""
    $p=Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $p.WaitForExit()
    if ($p.ExitCode -ne 0 -or !(Test-Path $artifact) -or (Get-Item $artifact).LastWriteTimeUtc -lt $started) {
        throw "No fresh $Platform output. See $log"
    }
}
if ($Platform -eq 'iOS') {
    tar.exe -czf "$dest/EchoHeist-Xcode.tgz" -C $dest Xcode
    if ($LASTEXITCODE) { throw 'Unable to package Xcode export.' }
    Get-FileHash "$dest/EchoHeist-Xcode.tgz"
} else {
    if ($artifact.EndsWith('.aab')) {
        $jdk=Join-Path (Split-Path $UnityEditor -Parent) 'Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin'
        $proof=& "$jdk/jarsigner.exe" '-J-Duser.language=en' -verify $artifact
        if ($LASTEXITCODE -ne 0 -or !($proof -match '^jar verified\.$') -or ($proof -match 'unsigned entries')) { throw "Invalid bundle signature." }
        $certificate=& "$jdk/keytool.exe" '-J-Duser.language=en' -printcert -jarfile $artifact
        if ($LASTEXITCODE -ne 0 -or !($certificate -match 'SHA256:')) { throw "Bundle has no readable signing certificate." }
        if ($Platform -eq 'AndroidRelease' -and ($certificate -match 'CN=Android Debug')) { throw "Debug certificate on release bundle." }
        $certificate | Select-String 'Owner:|SHA256:' | ForEach-Object { $_.Line }
    }
    Get-FileHash $artifact
}
