#!/usr/bin/env bash
set -euo pipefail
app="$RUNNER_TEMP/echo-qa-app/EchoHeist.app"
mkdir -p native-evidence
if [[ "$1" == build ]]; then
  mkdir -p "$RUNNER_TEMP/echo-sim"
  tar -xzf "$RUNNER_TEMP/EchoHeist-Simulator.tgz" -C "$RUNNER_TEMP/echo-sim"
  [[ $(/usr/libexec/PlistBuddy -c 'Print :UnityNotificationRequestAuthorizationOnAppLaunch' "$RUNNER_TEMP/echo-sim/Xcode/Info.plist") == false ]]
  xcodebuild -quiet -jobs 3 -project "$RUNNER_TEMP/echo-sim/Xcode/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release \
    -destination 'generic/platform=iOS Simulator' -derivedDataPath "$RUNNER_TEMP/echo-build" ARCHS="$(uname -m)" ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO build
  built=$(find "$RUNNER_TEMP/echo-build/Build/Products/Release-iphonesimulator" -maxdepth 1 -name '*.app' -print -quit)
  test -n "$built"; mkdir -p "$(dirname "$app")";ditto "$built" "$app"
  exit 0
fi
[[ ( "$1" == play || "$1" == accessibility ) && -f "$app/Info.plist" ]]
xcrun simctl list devices available -j >native-evidence/devices.json
runtime=$(xcrun --sdk iphonesimulator --show-sdk-version)
device=$(python3 -c 'import json,sys; groups=json.load(open("native-evidence/devices.json"))["devices"]; phones=[d for d in groups["com.apple.CoreSimulator.SimRuntime.iOS-"+sys.argv[1].replace(".","-")] if d["name"].startswith("iPhone")];print(next((d for d in phones if d["name"]=="iPhone 17 Pro"),phones[0])["udid"])' "$runtime")
dest="platform=iOS Simulator,id=$device"
xcrun simctl bootstatus "$device" -b >native-evidence/boot.log
xcrun simctl install "$device" "$app"
if [[ "$1" == play ]]; then
  exec bash tests/native/iphone-input.sh "$device"
fi
xcrun simctl launch "$device" com.complexsource.echoheist
sleep 8
xcrun simctl io "$device" screenshot native-evidence/first-launch.png
xcrun simctl terminate "$device" com.complexsource.echoheist
if ! command -v xcodegen >/dev/null; then
  curl -fsSL --retry 3 https://github.com/yonaskolb/XcodeGen/releases/download/2.49.0/xcodegen.zip -o "$RUNNER_TEMP/xcodegen.zip"
  printf '%s  %s\n' 'ae5598b33a19ad1e23e775d6648f97375c3529c970905f489358a21055b65e53' "$RUNNER_TEMP/xcodegen.zip" | shasum -a 256 --check
  unzip -oq "$RUNNER_TEMP/xcodegen.zip" -d "$RUNNER_TEMP/echo-probe-tools"
  binary=$(find "$RUNNER_TEMP/echo-probe-tools" -name xcodegen -type f -print -quit)
  export PATH="$(dirname "$binary"):$PATH"
fi
root="$PWD"
cd tests/native
xcodegen generate --spec Probe.yml
results="$RUNNER_TEMP/EchoProbe.xcresult"
trap 'xcrun simctl io "$device" screenshot "$root/native-evidence/last-screen.png" || true; if [[ -d "$results" ]]; then xcrun xcresulttool export attachments --path "$results" --output-path "$root/native-evidence/attachments" || true; fi' EXIT
xcodebuild -project EchoProbe.xcodeproj -scheme ProbeHost -destination "$dest" -parallel-testing-enabled NO \
  -resultBundlePath "$results" test
