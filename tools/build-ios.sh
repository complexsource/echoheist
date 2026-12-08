#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
version="$(awk '/^m_EditorVersion:/{ print $2 }' "$root/game/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
[[ "$(uname -s)" == Darwin ]] || { echo "A macOS Unity/Xcode builder is required." >&2; exit 1; }
[[ -x "$unity" ]] || { echo "Unity $version is missing at $unity." >&2; exit 1; }
xcodebuild -version
out="$root/Builds/iOS"
mkdir -p "$out"
"$unity" -batchmode -nographics -quit -projectPath "$root/game" -buildTarget iOS \
  -executeMethod ShadowPartner.Editor.MobileBuild.IosExport -logFile "$out/unity-export.log"
project="$out/Xcode/Unity-iPhone.xcodeproj"
test -f "$project/project.pbxproj"
echo "Xcode export verified at $project"
xcodebuild -project "$project" -scheme Unity-iPhone -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$out/ReactorZero.xcarchive" \
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO archive 2>&1 | tee "$out/xcode-archive.log"
test -f "$out/ReactorZero.xcarchive/Info.plist"
echo "Unsigned archive created at $out/ReactorZero.xcarchive"
