[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]{1,64}$')][string]$Candidate,
    [ValidateSet('WebGL','Android','iOS','AndroidBundle','AndroidRelease','iOSSimulator')][string[]]$Platforms=@('WebGL','Android','iOS'),
    [ValidateRange(13,2100000000)][int]$BuildNumber=13,
    [string]$UnityEditor=$env:UNITY_EDITOR
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$version=((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (!$UnityEditor) {
    $UnityEditor="$env:LOCALAPPDATA/ReactorZero/Unity/$version/Editor/Unity.exe"
    if (!(Test-Path -LiteralPath $UnityEditor)) { $UnityEditor="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe" }
}
$dest=New-Item -ItemType Directory -Force -Path "$root/Builds/Release100/$Candidate"
$previous=@($env:ECHO_CANDIDATE,$env:ECHO_BUILD_NUMBER,$env:ECHO_HOSTED)
try {
    $env:ECHO_CANDIDATE=$Candidate
    $env:ECHO_BUILD_NUMBER="$BuildNumber"
    $env:ECHO_HOSTED='1'
    foreach ($platform in $Platforms) {
        $target=$platform
        switch ($platform) {
            'WebGL' { $method='RunnerWeb'; $file='EchoWeb/index.html' }
            'Android' { $method='EchoAndroid'; $file='EchoHeist/Android/EchoHeist.apk' }
            'AndroidRelease' {
                foreach ($variable in 'ECHO_ANDROID_KEYSTORE','ECHO_ANDROID_ALIAS','ECHO_ANDROID_STORE_PASSWORD','ECHO_ANDROID_KEY_PASSWORD','ECHO_UPLOAD_SHA256') {
                    if (![Environment]::GetEnvironmentVariable($variable)) {throw "Release signing requires $variable in private configuration"}
                }
                $fingerprint=($env:ECHO_UPLOAD_SHA256 -replace ':','').Trim()
                $keytool=Join-Path (Split-Path $UnityEditor -Parent) 'Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool.exe'
                if ($fingerprint -notmatch '^[a-f0-9]{64}$' -or !(Test-Path -LiteralPath $env:ECHO_ANDROID_KEYSTORE -PathType Leaf)) {
                    throw 'Supply a valid upload certificate fingerprint and keystore file'
                }
                $entry=& $keytool -J-Duser.language=en -list -v -keystore $env:ECHO_ANDROID_KEYSTORE -storepass:env ECHO_ANDROID_STORE_PASSWORD -alias $env:ECHO_ANDROID_ALIAS 2>$null
                $summary=$entry -join [Environment]::NewLine
                if ($LASTEXITCODE -ne 0 -or $summary -notmatch 'PrivateKeyEntry' -or $summary -match 'Android Debug' -or
                    $summary -notmatch 'SHA256:\s*([A-Fa-f0-9:]{64,95})' -or ($Matches[1] -replace ':','') -ne $fingerprint) {
                    throw 'Unapproved or inaccessible upload key'
                }
                $method='EchoStoreBundle'; $target='Android'; $file='EchoHeist/AndroidRelease/EchoHeist-release.aab'
            }
            'AndroidBundle' { $method='EchoTestBundle'; $target='Android'; $file='EchoHeist/AndroidBundle/EchoHeist-test.aab' }
            'iOSSimulator' { $method='EchoIosSimulator'; $target='iOS'; $file='EchoHeist/Simulator/Xcode/Unity-iPhone.xcodeproj/project.pbxproj' }
            'iOS' { $method='EchoIos'; $file='EchoHeist/iOS/Xcode/Unity-iPhone.xcodeproj/project.pbxproj' }
        }
        $log=Join-Path $dest "$platform.log"
        $artifact=Join-Path $dest $file
        if(Test-Path -LiteralPath $artifact){throw "Use a new candidate name to preserve $artifact"}
        $options='-batchmode -nographics -quit -projectPath "{0}/game" -buildTarget {1} -executeMethod EchoHeist.Editor.MobileBuild.{2} -logFile "{3}"' -f $root,$target,$method,$log
        Write-Output "Starting $platform for $Candidate"
        $editor=Start-Process -FilePath $UnityEditor -ArgumentList $options -WindowStyle Hidden -PassThru
        $editor.WaitForExit()
        if($editor.ExitCode -ne 0 -or !(Test-Path -LiteralPath $artifact)){throw "Failed $platform export. See $log"}
        Get-FileHash -LiteralPath $artifact | Format-List
    }
} finally {
    $env:ECHO_CANDIDATE,$env:ECHO_BUILD_NUMBER,$env:ECHO_HOSTED=$previous
}
