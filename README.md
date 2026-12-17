# Echo Heist

**Test a local edit on both phones.** Double-click [Start Echo Heist.cmd](Start%20Echo%20Heist.cmd) on Windows. On the same trusted Wi-Fi, scan the [PC dashboard](http://127.0.0.1:8814/) QR with each phone's camera. Use Safari or Chrome in landscape. See [phone preview and native release builds](docs/PHONE-PREVIEW.md) for reload behavior, network access and signing.

[Play Echo Heist in landscape](https://echoheist.cxsource.tech/) on a phone or desktop. Open the link in Safari on iPhone and choose **Share → Add to Home Screen** for a shortcut. The first load requires internet access. On the public HTTPS site the browser stores a complete offline copy after the game opens. Keep the tab open until that download finishes. Offline launch depends on browser support and available storage. The operating system can evict the cache. A native install is separate.

**Echo Heist 1.0.0 · Build 33**, a [private release candidate](docs/BUILD-33.md), adds five district sentinels, Echo counters and movement assists. The public link above is independent of this branch. See the [store materials](docs/STORE-33.md) and [database recovery guide](tools/recovery/README.md). The [campaign](docs/BUILD-29.md) has 50 vaults across five districts, ten rooftop alternate escapes, optional practice and a 250-objective mastery track. Daily Heist cycles through all 50 vaults. Each weekly relay spans three districts. Both work offline.

Build 33 uses rules 11 for cloud saves and competition. Upgrade the API and player together after release approval. An unregistered run stays on this device. Registered guests can save private progress and upgrade to Google on the same player ID. Availability depends on the deployment. Google backup, friend sharing, rankings and events have separate controls. See the [Build 26 guide](docs/BUILD-26.md) for rollout checks and test limitations. Scores from earlier rules stay separate from the current rankings.

The [1.2 playtest](https://complexsource.github.io/echoheist/echo-heist/1.2/) is a separate save location.

For changed bookmarks, website saves or deployment details, see [Echo Heist addresses and saved games](docs/DEPLOYMENT-MIGRATION.md).

## Your first heist

Collect all the crystals and activate any amber floor switches. The exit lights up when the vault is ready. The three stars reward escape, a clean run and beating the target time. The first ten vaults introduce ladders, rail crossings, a lift, ice, conveyors, timed hazards, collapsing decks and a Warden who gets faster as you collect crystals.

Teal ladders in vaults 2, 3 and 5–10 give you a way around patrols. Robots use the gold ladders. Push sideways near the top or bottom to step onto a platform. Jump to leave a ladder early. The mint guide underneath a falling courier marks the next solid deck.

In Neon Junction, step on the left violet pad, dash right past the patrol, stop on the other pad and tap the violet double. Stay put as your Echo retraces your steps. Occupying both pads together powers a shortcut here and unlocks the exit in vaults 3, 7, 9 and 10. The mint racing ghost is a separate recording and cannot press a pad.

| Action | Touch | Keyboard |
| --- | --- | --- |
| Move | Drag on the lower left, or hold a direction on the stick | A / D or horizontal arrows |
| Climb | Push vertically near a ladder | W / S or vertical arrows |
| Jump | Tap for a hop or hold for height | Space |
| Dash | The blue lightning icon lets you stun a patrol or pass through a trap | Shift |
| Echo | The violet double replays up to 3.6 seconds of movement to lure patrols | E |
| Pause | Top right | P or Escape |

The stick keeps the current axis through a slight diagonal. Look for cyan lights on the ladder rails before moving vertically. Dash and Echo remember a press during the final 125 milliseconds of recharge. Jump takes priority if you swipe toward a ladder and tap Jump together.

Open **Vaults** and choose a district or drag the numbered path up or down to explore all 50 stops. You can also use the mouse wheel or arrow keys. Gold stars show your best campaign rating for each vault. Tap a stop to see its contract, target time and best score on the selected difficulty. **Play** starts that vault. **Map** opens the entire route. Zoom in and drag to inspect a section, then use **Full Route** to reset the view.

Choose **Vaults → Practice** to try any of the 50 vaults with unlimited lives. Difficulty still changes patrol speed and jump assistance. Practice keeps campaign saves, badges, stars, personal records and leaderboard scores untouched.

Tap an available vault's preview or choose **Guide** to watch a full-screen three-star route. The back arrow returns to the selected vault. Tap the speed to cycle through half, normal, double and quadruple speed. Choose **Take Control** to play from the current position on Normal with unlimited lives. A guide uses the actual simulation with recorded inputs. It never grants rewards. Several Neon Heights caches require detours. In later districts, check behind the starting gate of each crossing.

A gold Sentinel scans a single platform in Frozen Circuit, Reactor Depths and Chrono Core. Dash across its beam or send your Echo through it for 350 points. Staying inside for 0.48 seconds loses the stealth bonus and costs no life. The Warden gains speed at seven and fourteen crystals.

Ordinary drops onto a deck are safe. Missing the floor, contact with an active trap or touching an unstunned patrol costs a life and up to 100 points. Nonfatal hits return you to the last safe spot with two seconds of protection. Chain pickups within 2.25 seconds for increasing rewards. Each patrol pays one stun bonus per run.

Easy has five lives, slower opponents and assisted rooftop jumps. You control leaps over foundry gaps. Normal has three lives. Expert gives you one life. Settings include optional jump assistance, mirrored actions, larger buttons, a fixed joystick, a 30 fps battery mode, effects, haptics where supported and suit colors unlocked with stars. Daily runs use Normal rules with a time limit and no assisted jumps.

The campaign, personal top five per difficulty, achievements, daily best and settings live on the current device in the app or browser profile. Clearing site data removes web progress. A daily run leaves the campaign slot intact. The public game works without an account. No scores, saves or recordings are sent to an external service.

## Rewards and replays

Tap the rank in the upper right of the home screen to open **Operation Daybreak**. Clear Neon Heights to unlock the Dawn visor. Finish all five districts to restore the city grid. **Mastery** then suggests a missing contract, cache or clean three-star time. The 250 objectives are 150 stars, 50 caches and 50 campaign contracts. Each vault lists its contract beside the map. Each pays 50 credits once. The fifth and tenth unlock the Jade and Solar projections. Master the first 10 vaults to unlock the Nova pose and all 50 to earn Phantom rank. Tap an earned achievement to pin it as your title. In the Locker, drag the courier to turn it and use **Save Look** to remember the equipped outfit.

Each new star earns 30 credits. Finding a vault's hidden cache for the first time earns 40, and most new badges earn 15. Preview gear in the Locker. Three scarf colors unlock at 3, 10 and 20 stars. Daily Heist gives one stamp per completed UTC day, with gear on stamps 3, 5 and 7. Missed days keep your stamps. Duplicate gear converts to credits. Finish a weekly three-vault relay for 150 credits and the Comet trail before the Monday reset. Daily and weekly escapes keep your campaign save intact.

**Settings → Touch Layout** changes reach, opacity, stick response and personal ghosts. The current rules use a separate set of ghost recordings to keep replays consistent with the new collision rules. Existing campaign progress and personal scores remain. A ghost follows the fastest saved input recording for the selected vault and difficulty. Runs over four minutes, recordings over 18,000 encoded characters, and optional jump assistance on Normal or Expert are excluded from personal ghost storage. Score and time records remain available.

## Local Hub

After building WebGL, run `dotnet run --project service -c Release` with .NET 10 and open [the local player](http://127.0.0.1:8787/). Open Records → Local Hub. Only this local player loads the hub. The loopback service replays inputs before accepting a score. Use a second browser profile on the same computer for a separate ID, then filter by ID to race a friend's campaign ghost on an unlocked vault. Leaderboards are separate by vault, mode and event period. Choose high score or fastest time to retrieve the corresponding verified recording. The weekly board adds each player's three ordered legs. Partial relays are visible by leg. The v4 scoring rules have a separate local ranking file.

Use Back up profile to save progress, gear and records. Restore replaces those fields after confirmation. In-progress levels and local input tapes stay in browser storage. The random access key remains in that browser profile. Clearing the profile loses backup access. Files live under `Builds/local-hub`. This is a local development service with no public hosting, recovery service or cross-device account system.

To test, set `$env:ECHO_TEST_TAPES=(Resolve-Path Builds).Path` in PowerShell and run the simulation tests below. With the server running, `python tests/hub_test.py` checks score verification and ghost sharing. It creates test scores and profiles in that local store.

## Building Echo Heist

The Unity **6000.3.18f1** project under `game` contains the scene [EchoHeist.unity](game/Assets/Runner/EchoHeist.unity), shared C# rules and rendering. Select **Echo Heist** in the Unity editor menu after switching target, or use PowerShell on Windows.

```powershell
./tools/build-echo.ps1 WebGL
./tools/build-echo.ps1 Android
./tools/build-echo.ps1 iOS
```

The Android test bundle can be built with `./tools/build-echo.ps1 AndroidBundle`. Run `./tools/build-echo.ps1 AndroidBundle -VerifyBundleOnly` to check the existing test bundle again. Use the APK for direct device testing. For an owner-signed bundle, supply `ECHO_ANDROID_KEYSTORE` (absolute upload keystore path), `ECHO_ANDROID_ALIAS`, `ECHO_ANDROID_STORE_PASSWORD` and `ECHO_ANDROID_KEY_PASSWORD` through a private signing environment, then run `./tools/build-echo.ps1 AndroidRelease`. That command checks the signature, rejects a debug certificate and performs no upload. Keep credentials and build logs private.

Serve `Builds/EchoWeb` over HTTP or copy its contents to the Pages branch under `echo-heist/`. Android outputs an ARM64 test APK in `Builds/EchoHeist/Android` with the local Android debug certificate. The iOS export is in `Builds/EchoHeist/iOS/Xcode`. The hosted Mac workflow accepts the generated `EchoHeist-Xcode.tgz` from a draft release by numeric ID and SHA-256 with game set to EchoHeist. It produces an unsigned device archive. Store releases require owner signing credentials and separate device QA.

Run `dotnet run --project tests/Runner.Tests -c Release` for the deterministic gameplay routes. With Python Playwright and browser binaries installed, run `python tests/runner_web.py http://127.0.0.1:8769/ webkit` or use `chrome` as the last argument. Test an HTTP-served build with a fresh browser profile. Append `--all-vaults` to the Chrome test to exercise every daily map using simulated dates. Use `--route` separately to play Skyline Relay with keyboard and touch events, trigger a real extraction and open the leaderboard. Use Chrome with `--bench` to compare frame times, indexed draw calls and sound effects in normal and battery modes at the same viewport. Use Chrome with `--practice` to enter every vault, restart with unlimited lives, test stick release and verify campaign progress. Run Chrome with `--bridge` to test the Neon Junction shortcut, or `--layout` for mirrored touch controls, a weekly attempt and three landscape sizes. Use `--route --hub` on the local hub to verify a backup and a downloaded ghost. Run `--tour` to verify every route guide, timing controls and practice takeover. With the local hub and the test output folder configured above, run `--finale` to restore the two simulated endgame profiles in a fresh browser and check the debrief, mastery rewards and replay flow. Use `--presentation` to verify loss recovery, the guide shortcut and replacement prompts. Serve the web folder without the Local Hub on localhost, then run `--offline` with Chrome to check a full disconnected reload and resume. Run `python tools/bake-heist-icons.py` after changing the vector sheet in `tools/heist-icons.svg`. The generated atlas is checked in. Browser emulation cannot validate physical touch ergonomics, battery life or the native application.

The [earlier two-vault prototype](https://complexsource.github.io/echoheist/runner/) and original Reactor Zero campaign remain available in the project archive.

## Reactor Zero

Reactor Zero 0.2.0 is a ten-level, portrait 3D campaign for Android, iPhone and the web. Open the [Unity project](game/) with Unity **6000.3.18f1** (revision `5ebeb53e4c07`). The rules in `game/Assets/EchoHeist/Rules` compile into both Unity and the headless test runner. The first layout lives in `game/Assets/EchoHeist/Resources/ReactorZero.json`. The other chambers, par times and example routes are in [Campaign.cs](game/Assets/EchoHeist/Rules/Campaign.cs).

## Play on iPhone

Open [Reactor Zero in Safari](https://complexsource.github.io/echoheist/reactor-zero/) in portrait. No Apple Developer membership, installation or TestFlight invitation is required. For a Home Screen shortcut, use **Share → Add to Home Screen**. The game needs an internet connection to load. [Unity supports iOS Safari 15 and newer](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-browsercompatibility.html).

Choose **Levels** to jump to any of the ten chambers in the web player. **Watch example** demonstrates the whole three-run solution without awarding points. Drag on the left to steer, then tap **Lock Run** on A and B in turn. On the third run, collect the core and return to the exit. Scores and stars are local to this browser. Clearing the site's data can erase them.

## Build and check the browser player

Install the matching Web Build Support module. Close the project in Unity before using the PowerShell build script. Alternatively, switch the Editor to Web and choose **Reactor Zero → Build Web Player**.

```powershell
./tools/build-web.ps1
python -m http.server 8080 --bind 127.0.0.1 --directory Builds/Web
```

Open [the local player](http://127.0.0.1:8080/) on this computer. To run the browser regression suite in a second terminal, install the Python `playwright` package, run `python -m playwright install webkit`, then run `python tests/web_campaign.py http://127.0.0.1:8080/`. The test taps through the level selector and compares all ten example completions with the simulation results.

GitHub Pages serves the root of the separate `gh-pages` branch. Publish only the contents of `Builds/Web`, including `.nojekyll`. Unity uses hashed filenames and a gzip fallback for hosts without custom compression headers.

## Play in the Unity Editor

1. Add the `game` folder in Unity Hub and open it with the pinned editor.
2. Open `Assets/EchoHeist/Scenes/ReactorZero.unity` and use a portrait Game view. Press Play.
3. Choose **Start mission** or **Watch example**. Use WASD or the arrow keys, Space to Dash, Enter to Lock or advance, and Escape to pause. On phones, drag in the left control area and use the buttons on the right.

## Campaign and scoring

Lock the first route on A and the second on B. On the third run, the two echoes hold the plates so you can recover the green crystal and return to the amber exit. Each run lasts up to 20 seconds. In ferry chambers, walk toward the far side from the waiting shuttle. It returns with you after pickup. The pulsing gates show a countdown and stay open for a runner already inside the threshold.

| Chamber | Challenge | Three-star time target |
| --- | --- | --- |
| 01 Reactor Zero | Record both routes and extract | 18 s |
| 02 Split Circuit | Choose a lane around the divider | 19 s |
| 03 Switchback | Zigzag through offset walls | 23 s |
| 04 Pulse Lock | Time a three-second gate cycle | 22 s |
| 05 Sky Ferry | Board a moving platform twice | 23 s |
| 06 Crossfire | Dodge a second patrol | 21 s |
| 07 Sidewinder | Cross a pulsing gate at the far end | 27 s |
| 08 Deep Transfer | Approach a side dock through cover | 25 s |
| 09 Double Shift | Combine two patrols with a timed gate | 27 s |
| 10 Event Horizon | Carry the core back across the ferry and both patrols | 29 s |

Each locked route earns 500 points. Returning the core earns 1,000 more. A clean clear adds 500 points. Every unused simulation tick from a 1,800-tick allowance is worth one point. Retries consume this allowance. Only completed missions bank points.

One star rewards extraction, one rewards meeting par and one rewards zero hits. Every clear unlocks the next chamber. **Levels** shows the sum of the best score for each chamber and the stars earned. The game saves these records and fastest times on the device. **Watch replay** on the results screen plays the most recent clear, including retries. Examples and playback runs never add points or unlock levels.

## Headless verification

With the .NET 10 SDK, run:

```sh
dotnet run --project tests/Simulation.Tests
```

The runner checks all ten solutions at 17, 30, 60 and 144 FPS schedules, compares recorded and replayed poses tick by tick, and verifies gate timing, ferry rides, retry costs, stars and saved personal bests. It also checks the original Reactor Zero golden replay.

## Android

In Unity Hub, add Android Build Support to the pinned editor including Android SDK & NDK Tools and OpenJDK. Activate the editor on the build host and use Unity's bundled Android toolchain.

```powershell
pwsh -NoProfile -File tools/build-android.ps1
```

If you use the user-folder Unity copy set up on this PC, pass its executable explicitly:

```powershell
pwsh -NoProfile -File tools/build-android.ps1 -UnityEditor "$env:LOCALAPPDATA/ReactorZero/Unity/6000.3.18f1/Editor/Unity.exe"
```

The development lane targets ARM64 and uses Unity's debug signing. A successful run writes `Builds/Android/ReactorZero-dev.apk`, its SHA-256 in the command output, and logs in the same directory. Use the SDK's `apksigner verify --print-certs` to verify signing and `adb install -r` on a connected ARM64 phone to install it.

The separate `-Release` lane produces an AAB. Supply `REACTOR_ANDROID_APP_ID`, `REACTOR_ANDROID_KEYSTORE`, `REACTOR_ANDROID_STORE_PASSWORD`, `REACTOR_ANDROID_ALIAS`, and `REACTOR_ANDROID_KEY_PASSWORD` through an authorized signing environment. The development application ID is `com.complexsource.echoheist.prototype`.

## iOS

On a Mac, install and activate the pinned Unity editor with iOS Build Support, install compatible Xcode, and select its developer directory. Run:

```sh
bash tools/build-ios.sh
```

Set `UNITY_EDITOR` if the Editor is outside the Unity Hub install path. The script checks for the generated Xcode project and runs an unsigned device archive. See `Builds/iOS/` for artifacts and independent Unity and Xcode logs. The manual workflow at `.github/workflows/ios.yml` runs the same script on a registered self-hosted macOS runner labeled `unity-6000.3.18f1`.

For device distribution, assign an authorized Apple Developer team and confirmed bundle ID to the generated Xcode project, then archive with signing enabled. Verify the signing and device install independently. Keep all certificates, private keys and profiles in the build host's signing environment.

### From Windows with a GitHub-hosted Mac

Generate a fresh export after changing the game. Close the Unity Editor for this project, then run this from the repository root:

```powershell
pwsh -NoProfile -File tools/export-ios.ps1 -UnityEditor "$env:LOCALAPPDATA/ReactorZero/Unity/6000.3.18f1/Editor/Unity.exe"
```

The manual **Archive an iOS export on a hosted Mac** workflow compiles the export with Xcode on GitHub's `macos-26` runner. It uses the generated C++ and Apple Silicon build tools already inside `ReactorZero-Xcode.tgz`. The Mac needs Xcode only for this workflow. The result is an unsigned device archive and the Xcode log. GitHub bills hosted runner time according to the repository plan. [GitHub runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)

1. Save a **draft release** in the source repository, attach `Builds/iOS/ReactorZero-Xcode.tgz`, and leave it as a draft. Its numeric ID is available from the GitHub releases API to collaborators with push access. This keeps the generated Unity build tools out of the public source tree.
2. Run `Get-FileHash Builds/iOS/ReactorZero-Xcode.tgz -Algorithm SHA256` on Windows.
3. In GitHub Actions, select **Archive an iOS export on a hosted Mac**, enter the draft release ID and digest, and run it. Download the workflow artifact for the archive and log. The workflow retains these for three days. On a public repository, signed-in GitHub users can download workflow artifacts.

### Unity Build Automation and TestFlight

The source repository is `complexsource/echoheist`. In the Unity Dashboard, connect it under **Development → Build Automation → Source control**. Create an iOS configuration with branch `main`, project subfolder `game`, Unity `6000.3.18f1` and a compatible macOS/Xcode builder. Use the enabled Reactor Zero scene from Build Settings. Keep scheduling manual while testing. [Connect GitHub](https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system) · [Configure the builder](https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview)

For TestFlight, the account owner needs an active Apple Developer Program membership, access to App Store Connect, a registered bundle ID and a matching app record. Configure the target with the approved ID, an Apple Distribution certificate and its private key in a password-protected P12, and a matching App Store provisioning profile. Store these in the builder's credential manager. Set a positive build number for the first signed build and increment it for each upload. The 0.2.0 Windows export uses iOS build number 1. From Windows, use the macOS builder or the App Store Connect API to deliver the signed IPA. After Apple processes it, assign the build to an internal tester group. Open the invitation in TestFlight on the iPhone. [Unity iOS signing](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-ios-application) · [Apple build uploads](https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/) · [Apple internal testing](https://developer.apple.com/help/app-store-connect/test-a-beta-version/add-internal-testers/)

See [build status and mobile QA](docs/BUILD-STATUS.md) for verification evidence.
