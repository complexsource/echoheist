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

See [build status and mobile QA](docs/BUILD-STATUS.md) for verification evidence.
