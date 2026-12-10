# Echo Heist 1.0.0 release record

1.0.0 is the public release line following internal 1.6.0 builds. Preserve the application ID, storage keys and competitive rules independently of the marketing label. Advance platform build counters beyond Android 12 and iOS 11. Do not use a lexicographic version comparison to decide whether a save can load.

## Reference and recovery

Reference commit `cfdcc0c` has a matching Unity WebGL release and rules pack under `hosting/release`. The 6th input protocol runs at 60 Hz with a 14,400 tick limit. The 216-sample Echo, ten vault order, legacy campaign records and original 50 mastery marks form the compatibility baseline. Preserve `echo.profile.1`, `echo.run.1`, `echo.level.1`, `echo.tape.6` and the per-mode personal tapes. Do not renumber existing bits. A rules-breaking change needs a separate version and a migration test.

Run `python -B tests/release_gate.py` to build and execute the simulation through the .NET host. The SHA-256 fixtures cover all ten full Normal input streams. Add `--staging` on a committed candidate to exercise the exact Git hosting tree in temporary Linux containers on loopback, with random test credentials. This checks server replay, host boundaries, admin sessions and an actual dump and restore into a second schema. Requires the .NET 10 runtime and SDK support, Docker with Node 24 and MariaDB 11.4, and free loopback port 18772. No player database is used. The restored database is discarded with the test container.

Keep feature branches out of automatic production publishing. Only promote a matching player, API and verifier after both gates, native artifacts, physical play evidence and a deployment recovery check. Emergency recovery uses a reviewed revert on the release branch and a compatible data snapshot. Never overwrite live transactions with a test dump.

## Evidence register

- 11 Dec 2026. Reference simulation passed all 30 vault and mode combinations, 24 achievements, ten guide runs, 50 objectives, 4,800 layout edits and 180,000 randomized ticks with zero managed allocation in the measured loops.
- Isolated Node 24 and MariaDB passed all ten replay comparisons, tamper rejection, duplicate best prevention, proxy and session controls and a disposable database restore. This does not establish production backup access or disaster recovery time.
- Preserve offline play. Keep collection of new analytics, push, ads and payment offers off by default. Use opt-in, pseudonymous event records without input tapes, device IDs, email, player names or tokens. Before activation approve audience and countries, processor terms and retention.
- Pending gates include a fresh matched native and web candidate, a real iOS and Android device matrix, signing and store accounts, provider configuration, production recovery evidence, independent sensitive-change review and player validation. No public release is certified here.

## Reference candidate 13

Use `./tools/export-candidate.ps1 -Candidate Reference13 -BuildNumber 13` with a fresh name for each export. Set `ANDROID_SDK_ROOT` to the Unity SDK, then run `python -B tests/candidate.py Builds/Release100/Reference13 --build 13`. The revisioned folders protect previous package outputs. Build 13 matched version 1.0.0 across the WebGL player, debug-certificate ARM64 APK and unsigned Xcode export, including orientation and package ID checks. No physical installation or native iOS archive is implied. These reference artifacts predate the new gameplay and policy gates. Never publish them as a final release.

See [launch market review](LAUNCH-MARKETS.md). No SDK for advertising or payments is enabled.

## First Escape candidate 14

The Home route now starts a guest immediately, with the full instructions available in Settings. The first two floor markers teach the Echo using real recorded movement. This exercise cannot change score. Walk from the starting marker to the first crystal and cast while the second marker is occupied. The hint panel on Pause and Loss leads to the map, checkpoint practice and the recorded guide. Normal campaign offers one checkpoint continue after the third loss. It persists through restart, retains pickups and gives a clear-only star. It cannot submit to a board, earn extra challenge marks or set a personal best.

Client sessions outside loopback keep online features restricted. Previously linked devices retain the deletion path. The server-side controls must be promoted with the client before distribution. Keep build 13 internal. Real handset review, first-time-player comprehension, internationalization, all later roadmap phases and commercial review are outstanding.

Reproduce the Unity checks with a loopback HTTP server at the export root and `python -B tests/runner_web.py <url> chrome --recovery`. Also run two-thumbs, ascent, feedback, offline, route, practice, devices, lines and tune. The device emulation in these tests is distinct from physical validation.

### 11 December evidence

Build 14 passed Chromium checks for recovery, first escape, two thumbs, map and camera, feedback, offline restoration, ten practice rooms, eight layouts, transitions, control tuning and mirrored controls. WebKit passed recovery, transitions and ascent. The third-loss case uses real patrol contacts, switches into practice, returns to the pending choice, continues and reloads the saved attempt. A second loss permits only a restart. The matching verifier passed all ten historical scores and times and the Linux database restore drill.

One default-JIT benchmark measured 12,336 allocated bytes, above the unchanged 8,192-byte limit. An immediate repeat measured zero. Three further runs with tiered recompilation disabled measured zero. The repeatable measurement gate now disables tiering in its test process and prints PASS after checking the ceiling. This does not establish native allocation or power behavior. Retain physical profiling as a release gate.
