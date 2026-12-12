#!/usr/bin/env bash
set -euo pipefail
device=$1
tools_dir="$RUNNER_TEMP/echo-input"
mkdir -p "$tools_dir" native-evidence
curl -fsSL --retry 3 --max-time 100 https://github.com/cameroncooke/AXe/releases/download/v2.2.0/AXe-macOS-v2.2.0-universal.tar.gz -o "$tools_dir/cli.tgz"
printf '%s  %s\n' '456772eeec29cc3a4bcdf7f8fa46dfea39aa5e21350feea027e7e7c2f1c76922' "$tools_dir/cli.tgz" | shasum -a 256 --check
tar -xzf "$tools_dir/cli.tgz" -C "$tools_dir"
axe=$(find "$tools_dir" -type f -name axe -print -quit)
test -x "$axe"
xcrun --sdk macosx swiftc tests/native/ScreenText.swift -o "$tools_dir/screen-text"
observe(){
  local name=$1 terms=$2 screenshot="native-evidence/$1.png"
  for attempt in {1..18}; do
    xcrun simctl io "$device" screenshot "$screenshot" 2>/dev/null
    if point=$("$tools_dir/screen-text" "$screenshot" "$terms"); then echo "Observed $name ($point)";return;fi
    sleep 1
  done
  echo "Missing screen text: $name ($terms)" >&2;return 1
}
tap_text(){
  observe "$1" "$2"
  read -r x y <<<"$point"
  "$axe" tap -x "$x" -y "$y" --udid "$device"
  sleep 1
}
pkg=com.complexsource.echoheist
xcrun simctl launch "$device" "$pkg"
tap_text age 'enter your age'
observe input 'cancel'
"$axe" type 26 --udid "$device"
tap_text entered 'done'
tap_text submit 'continue'
tap_text welcome 'play as a guest'
tap_text guest 'play offline'
observe home 'daily heist|locker'
xcrun simctl terminate "$device" "$pkg"
xcrun simctl launch "$device" "$pkg"
observe returning 'daily heist|locker'
tap_text play 'play as guest|start heist|play next|resume heist'
observe campaign 'crystal|lives|training|skip|left stick'
echo 'PASS iPhone native input, age entry, guest choice, remembered profile and campaign'
