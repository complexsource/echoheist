#!/usr/bin/env bash
set -euo pipefail
mkdir -p native-evidence "$RUNNER_TEMP/echo-sim"
tar -xzf "$RUNNER_TEMP/EchoHeist-Simulator.tgz" -C "$RUNNER_TEMP/echo-sim"
device=$(xcrun simctl list devices available -j | python3 -c 'import json,sys; groups=json.load(sys.stdin)["devices"]; print(next(d["udid"] for k in reversed(sorted(groups)) if ".iOS-" in k for d in groups[k] if d["name"].startswith("iPhone")))')
xcrun simctl boot "$device" || true
xcrun simctl bootstatus "$device" -b
dest="platform=iOS Simulator,id=$device"
xcodebuild -quiet -project "$RUNNER_TEMP/echo-sim/Xcode/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release \
  -destination "$dest" -derivedDataPath "$RUNNER_TEMP/echo-build" ARCHS=x86_64 ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO build
app=$(find "$RUNNER_TEMP/echo-build/Build/Products/Release-iphonesimulator" -maxdepth 1 -name '*.app' -print -quit)
test -n "$app";xcrun simctl install "$device" "$app"
command -v xcodegen >/dev/null || brew install xcodegen
root="$PWD"
cd tests/native
xcodegen generate --spec Probe.yml
results="$RUNNER_TEMP/EchoProbe.xcresult"
trap 'xcrun simctl io "$device" screenshot "$root/native-evidence/last-screen.png" || true; if [[ -d "$results" ]]; then xcrun xcresulttool export attachments --path "$results" --output-path "$root/native-evidence/attachments" || true; fi' EXIT
xcodebuild -project EchoProbe.xcodeproj -scheme ProbeHost -destination "$dest" -parallel-testing-enabled NO \
  -resultBundlePath "$results" test
