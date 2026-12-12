#!/usr/bin/env bash
set -euo pipefail
mkdir -p native-evidence "$RUNNER_TEMP/echo-sim"
tar -xzf "$RUNNER_TEMP/EchoHeist-Simulator.tgz" -C "$RUNNER_TEMP/echo-sim"
[[ $(/usr/libexec/PlistBuddy -c 'Print :UnityNotificationRequestAuthorizationOnAppLaunch' "$RUNNER_TEMP/echo-sim/Xcode/Info.plist") == false ]]
device=$(xcrun simctl list devices available -j | python3 -c 'import json,sys; groups=json.load(sys.stdin)["devices"]; print(next(d["udid"] for k in reversed(sorted(groups)) if ".iOS-" in k for d in groups[k] if d["name"].startswith("iPhone")))')
xcrun simctl bootstatus "$device" -b >"$RUNNER_TEMP/echo-boot.log" &
boot=$!
dest="platform=iOS Simulator,id=$device"
app="$RUNNER_TEMP/echo-qa-app/EchoHeist.app"
if [[ ! -e "$app/Info.plist" ]]; then
  xcodebuild -quiet -project "$RUNNER_TEMP/echo-sim/Xcode/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release \
    -destination 'generic/platform=iOS Simulator' -derivedDataPath "$RUNNER_TEMP/echo-build" ARCHS=x86_64 ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO build
  built=$(find "$RUNNER_TEMP/echo-build/Build/Products/Release-iphonesimulator" -maxdepth 1 -name '*.app' -print -quit)
  test -n "$built"; mkdir -p "$(dirname "$app")";ditto "$built" "$app"
fi
echo 'SIMULATOR_APP_READY=true' >>"$GITHUB_ENV"
wait "$boot";xcrun simctl install "$device" "$app"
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
