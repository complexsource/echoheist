# Shadow Partner — Reactor Zero

## Shadow Runner

[Play Shadow Runner in landscape](https://complexsource.github.io/shadowpartner/runner/). The same Unity project now also contains a separate two-stage platform game. The original Reactor Zero campaign stays at the root URL.

- **Skyline Relay** has eight crystals, a rooftop jump and a lower maintenance route. **Molten Vault** has ten crystals and a moving lift across the lava.
- Drag on the lower left to run. Push up or down beside a ladder to climb. Tap the playfield to jump. Running toward designated gaps triggers an automatic leap. Use the cyan button to dash through a patrol or the purple button to send a decoy.
- Collect every crystal and enter the green portal. Quick consecutive pickups increase the score. A hit costs 100 points, and a fall returns you to a safe spot. Finishing, beating the time target and avoiding hits each earn one star. Best scores stay in browser storage when available.
- Tap pause or the stage name to switch stages, retry or change sound. On a keyboard, use arrows or WASD, Space to jump, Shift to dash, E for the decoy, Esc to pause and 1 or 2 to switch.

The scene is `game/Assets/Runner/ShadowRunner.unity`. Its fixed-camera presentation combines original pre-rendered scenery with 3D articulated characters, spinning collectibles, a moving lift, dynamic lights and particle effects. The PNG scenery is stored as Unity TextAssets with the extension `.png.bytes` to preserve the original pixels on WebGL. The browser controls live under `web/runner`.

Build with `./tools/build-web.ps1 -Runner` or choose **Shadow Runner → Build Web Player** with Web active in the Editor. Serve `Builds/Runner` over HTTP. Publish only its contents to `runner/` in the Pages branch. Use the default build without the switch for Reactor Zero.

Run the deterministic pickup, platform, lift and portal checks with `dotnet run --project tests/Runner.Tests -c Release`. With Python Playwright and WebKit installed, run `python tests/runner_web.py https://complexsource.github.io/shadowpartner/runner/` to exercise the browser UI.

## Reactor Zero

Reactor Zero 0.2.0 is a ten-level, portrait 3D campaign for Android, iPhone and the web. Open the [Unity project](game/) with Unity **6000.3.18f1** (revision `5ebeb53e4c07`). The rules in `game/Assets/ShadowPartner/Rules` compile into both Unity and the headless test runner. The first layout lives in `game/Assets/ShadowPartner/Resources/ReactorZero.json`. The other chambers, par times and example routes are in [Campaign.cs](game/Assets/ShadowPartner/Rules/Campaign.cs).

## Play on iPhone

Open [Reactor Zero in Safari](https://complexsource.github.io/shadowpartner/) in portrait. No Apple Developer membership, installation or TestFlight invitation is required. For a Home Screen shortcut, use **Share → Add to Home Screen**. The game needs an internet connection to load. [Unity supports iOS Safari 15 and newer](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-browsercompatibility.html).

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
2. Open `Assets/ShadowPartner/Scenes/ReactorZero.unity` and use a portrait Game view. Press Play.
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

The separate `-Release` lane produces an AAB. Supply `REACTOR_ANDROID_APP_ID`, `REACTOR_ANDROID_KEYSTORE`, `REACTOR_ANDROID_STORE_PASSWORD`, `REACTOR_ANDROID_ALIAS`, and `REACTOR_ANDROID_KEY_PASSWORD` through an authorized signing environment. The development application ID is `com.shadowpartner.reactorzero.dev`.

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

The source repository is `complexsource/shadowpartner`. In the Unity Dashboard, connect it under **Development → Build Automation → Source control**. Create an iOS configuration with branch `main`, project subfolder `game`, Unity `6000.3.18f1` and a compatible macOS/Xcode builder. Use the enabled Reactor Zero scene from Build Settings. Keep scheduling manual while testing. [Connect GitHub](https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system) · [Configure the builder](https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview)

For TestFlight, the account owner needs an active Apple Developer Program membership, access to App Store Connect, a registered bundle ID and a matching app record. Configure the target with the approved ID, an Apple Distribution certificate and its private key in a password-protected P12, and a matching App Store provisioning profile. Store these in the builder's credential manager. Set a positive build number for the first signed build and increment it for each upload. The 0.2.0 Windows export uses iOS build number 1. From Windows, use the macOS builder or the App Store Connect API to deliver the signed IPA. After Apple processes it, assign the build to an internal tester group. Open the invitation in TestFlight on the iPhone. [Unity iOS signing](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-ios-application) · [Apple build uploads](https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/) · [Apple internal testing](https://developer.apple.com/help/app-store-connect/test-a-beta-version/add-internal-testers/)

See [build status and mobile QA](docs/BUILD-STATUS.md) for verification evidence.
