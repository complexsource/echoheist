# Shadow Partner — Reactor Zero

Milestone 1 is a portrait Unity C# mission. Open the [Unity project](game/) with Unity **6000.3.18f1** (revision `5ebeb53e4c07`). The rules in `game/Assets/ShadowPartner/Rules` compile into both Unity and the headless test runner. The mission layout lives in `game/Assets/ShadowPartner/Resources/ReactorZero.json`.

## Play in the Unity Editor

1. Add the `game` folder in Unity Hub and open it with the pinned editor.
2. Open `Assets/ShadowPartner/Scenes/ReactorZero.unity` and use a portrait Game view. Press Play.
3. Choose **Start mission** or **Watch example**. Use WASD or the arrow keys, Space to Dash, Enter to Lock or advance, and Escape to pause. On phones, drag in the left control area and use the buttons on the right.

## Headless verification

With the .NET 10 SDK, run:

```sh
dotnet run --project tests/Simulation.Tests
```

The runner compares both echoes against the source poses at corresponding ticks, checks the final pose holds and gate behavior, and verifies the committed input replay and score. It also executes the example with 17, 30, 60 and 144 FPS schedules.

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

For TestFlight, the account owner needs an active Apple Developer Program membership, access to App Store Connect, a registered bundle ID and a matching app record. Configure the target with the approved ID, an Apple Distribution certificate and its private key in a password-protected P12, and a matching App Store provisioning profile. Store these in the builder's credential manager. Set a positive build number for the first signed build and increment it for each upload. The Windows export in this milestone uses development build number 0. From Windows, use the macOS builder or the App Store Connect API to deliver the signed IPA. After Apple processes it, assign the build to an internal tester group. Open the invitation in TestFlight on the iPhone. [Unity iOS signing](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-ios-application) · [Apple build uploads](https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/) · [Apple internal testing](https://developer.apple.com/help/app-store-connect/test-a-beta-version/add-internal-testers/)

See [build status and mobile QA](docs/BUILD-STATUS.md) for verification evidence.
