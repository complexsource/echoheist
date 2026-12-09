#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
version="$(awk '/^m_EditorVersion:/{ print $2 }' "$root/game/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
[[ "$(uname -s)" == Darwin ]] || { echo "A macOS Unity/Xcode builder is required." >&2; exit 1; }
xcodebuild -version
product="${PRODUCT:-ReactorZero}"
[[ "$product" == ReactorZero || "$product" == EchoHeist ]] || exit 2
out="$root/Builds/iOS"
mkdir -p "$out"
case "${1:-}" in
  '')
    [[ "$product" == ReactorZero ]] || { echo 'For Echo Heist, use --archive-export with the Unity Xcode export.' >&2; exit 2; }
    [[ -x "$unity" ]] || { echo "Unity $version is missing at $unity." >&2; exit 1; }
    "$unity" -batchmode -nographics -quit -projectPath "$root/game" -buildTarget iOS \
      -executeMethod ShadowPartner.Editor.MobileBuild.IosExport -logFile "$out/unity-export.log"
    ;;
  --archive-export) ;;
  *) echo "Usage: bash tools/build-ios.sh [--archive-export]" >&2; exit 2 ;;
esac
project="$out/Xcode/Unity-iPhone.xcodeproj"
test -f "$project/project.pbxproj"
echo "Xcode export verified at $project"
xcodebuild -project "$project" -scheme Unity-iPhone -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$out/$product.xcarchive" \
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO archive 2>&1 | tee "$out/xcode-archive.log"
test -f "$out/$product.xcarchive/Info.plist"
apps=("$out/$product.xcarchive/Products/Applications/"*.app)
[[ ${#apps[@]} -eq 1 && -f "${apps[0]}/Info.plist" ]]
executable=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "${apps[0]}/Info.plist")
xcrun lipo "${apps[0]}/$executable" -verify_arch arm64
echo "Unsigned archive created at $out/$product.xcarchive"
