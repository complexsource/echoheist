#!/usr/bin/env bash
set -euo pipefail
case "$1" in EchoHeist.apk|EchoHeist-Simulator.tgz) ;; *) exit 2;; esac
[[ "$RELEASE_ID" =~ ^[0-9]+$ && "$EXPECTED_SHA" =~ ^[a-fA-F0-9]{64}$ ]]
id=$(gh api "repos/$GITHUB_REPOSITORY/releases/$RELEASE_ID" --jq "select(.draft) | .assets[] | select(.name==\"$1\") | .id")
[[ "$id" =~ ^[0-9]+$ ]]
for attempt in 1 2 3; do
  if gh api -H 'Accept: application/octet-stream' "repos/$GITHUB_REPOSITORY/releases/assets/$id" > "$RUNNER_TEMP/$1" 2>"$RUNNER_TEMP/input-error" &&
     printf '%s  %s\n' "$EXPECTED_SHA" "$RUNNER_TEMP/$1" | shasum -a 256 --check; then exit 0; fi
  echo "Input transfer $attempt failed"
  sleep 3
done
exit 1
