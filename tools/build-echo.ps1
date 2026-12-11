param(
    [ValidateSet('Android','AndroidBundle','AndroidRelease','iOS','WebGL')][string]$Platform='WebGL',
    [string]$UnityEditor=$env:UNITY_EDITOR,
    [switch]$VerifyBundleOnly,
    [string]$BundlePath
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
if ($BundlePath -and !$VerifyBundleOnly) { throw 'Use -BundlePath only with -VerifyBundleOnly.' }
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
if ($VerifyBundleOnly) {
    if ($BundlePath) { $artifact=(Resolve-Path -LiteralPath $BundlePath).Path }
    if (!(Test-Path -LiteralPath $artifact -PathType Leaf) -or !($artifact.EndsWith('.aab'))) {
        throw 'Supply an existing .aab file to verify.'
    }
} else {
    $started=[datetime]::UtcNow
    $arguments="-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget $target -executeMethod EchoHeist.Editor.MobileBuild.$entry -logFile `"$log`""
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
        $bundletool=Get-ChildItem (Join-Path $jdk '../../Tools') -Filter 'bundletool-all-*.jar' | Select-Object -First 1
        if (!$bundletool) { throw 'Install the Unity Android Build Support tools including bundletool.' }
        $java=Join-Path $jdk 'java.exe'
        & $java -jar $bundletool.FullName validate "--bundle=$artifact" | Out-Null
        if ($LASTEXITCODE) { throw 'Invalid Android App Bundle.' }
        $manifest=& $java -jar $bundletool.FullName dump manifest "--bundle=$artifact"
        if ($LASTEXITCODE) { throw 'Unable to inspect Android manifest.' }
        $app=([xml]($manifest -join [Environment]::NewLine)).manifest
        $target=[int]$app.'uses-sdk'.targetSdkVersion
        if ($app.package -ne 'com.complexsource.echoheist' -or $target -lt 36 -or
            $app.application.debuggable -eq 'true' -or $app.application.testOnly -eq 'true' -or
            [int]$app.versionCode -lt 1) { throw 'Check the Play package ID, build number, target SDK and release flags.' }
        $config=& $java -jar $bundletool.FullName dump config "--bundle=$artifact"
        if ($LASTEXITCODE -or !($config -match 'PAGE_ALIGNMENT_16K')) { throw 'Expected 16 KB bundle alignment.' }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip=[IO.Compression.ZipFile]::OpenRead($artifact)
        try {
            if (!$zip.GetEntry('base/lib/arm64-v8a/libil2cpp.so') -or !$zip.GetEntry('base/lib/arm64-v8a/libunity.so')) { throw 'ARM64 Unity player is missing.' }
        } finally { $zip.Dispose() }
        Write-Output "$($app.package) $($app.versionName) ($($app.versionCode)), ARM64, target API $target, 16 KB bundle alignment"
    }
    Get-FileHash $artifact
}
