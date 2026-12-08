param([string]$UnityEditor = $env:UNITY_EDITOR)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content "$root/game/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
if (!$UnityEditor) { $UnityEditor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe" }
if (!(Test-Path -LiteralPath $UnityEditor)) { throw "Unity $version is missing at $UnityEditor." }
$support = Join-Path (Split-Path $UnityEditor -Parent) 'Data/PlaybackEngines/iOSSupport/UnityEditor.iOS.Extensions.dll'
if (!(Test-Path -LiteralPath $support)) { throw "Install iOS Build Support for Unity $version." }

$out = Join-Path $root 'Builds/iOS'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$log = Join-Path $out 'unity-ios-export.log'
$arguments = "-batchmode -nographics -quit -projectPath `"$root/game`" -buildTarget iOS -executeMethod ShadowPartner.Editor.MobileBuild.IosExport -logFile `"$log`""
$editor = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$editor.WaitForExit()
if ($editor.ExitCode -ne 0) { throw "Unity exited with $($editor.ExitCode). Read $log." }
if (!(Test-Path -LiteralPath "$out/Xcode/Unity-iPhone.xcodeproj/project.pbxproj")) { throw 'Missing Xcode project.' }

$archive = Join-Path $out 'ReactorZero-Xcode.tgz'
$temporary = Join-Path $out ("ReactorZero-Xcode-" + [guid]::NewGuid().ToString('N') + '.tgz')
try {
    & tar.exe -czf $temporary -C $out Xcode
    if ($LASTEXITCODE) { throw 'Packaging the Xcode export failed.' }
    $members = & tar.exe -tzf $temporary
    if ($LASTEXITCODE -or $members -notcontains 'Xcode/Unity-iPhone.xcodeproj/project.pbxproj') {
        throw 'The compressed export could not be verified.'
    }
    Move-Item -LiteralPath $temporary -Destination $archive -Force
} finally {
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
}
Get-FileHash -LiteralPath $archive -Algorithm SHA256
