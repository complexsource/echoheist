# Echo Heist on Windows and phones

1. Connect the Windows PC, iPhone and Android phone to the same trusted Wi-Fi.
2. Double-click **Start Echo Heist.cmd** in the project root. Keep the terminal open. The [PC dashboard](http://127.0.0.1:8814/) shows a QR for this session. Opening the launcher twice reopens the dashboard.
3. Scan the same QR with each phone's camera. Choose Safari on iPhone or Chrome on Android and rotate to landscape. Keep the tab active. There is no phone app, cable or developer login to set up.
4. Edit your normal project and save. The dashboard reports build status. Double-click **Stop Echo Heist.cmd** when finished. A running compile finishes first. Scan a fresh code each time you restart.

## What reloads

- Changes to `web/runner/runner.css` apply in place. Changes to `runner.js` and the manifest reload the page.
- Saved Unity C#, scenes, assets, packages, project settings and the Unity HTML template rebuild in an isolated project under `Builds/PhonePreview/work`. You can keep the main editor open. The preview uses the same Unity WebGL export method and rendering settings as the published game. A clean build takes minutes. The Unity import cache is reused.
- A successful build reloads connected pages. A failed build leaves the previous player accessible. Read `Builds/PhonePreview/unity.log`, correct the problem and save. The game requests a normal campaign checkpoint before reloading. Resume from the menu. Practice and timed runs can restart. Changes to rules or level data may invalidate a save.
- This is the browser player. Browser storage is separate from GitHub Pages and native saves. Changing the PC's address changes the browser origin. The offline worker and the local leaderboard service stay out of the LAN preview. Use native builds to validate haptics, thermal behavior, graphics drivers, and store behavior.

## Access and troubleshooting

The launcher uses Python 3.11+ with pip and Unity 6000.3.18f1 with Web Build Support. The first launch installs the pinned QR library under the ignored build folder. Set `UNITY_EDITOR` to Unity.exe if needed. Avoid editing the generated project or running two preview compiles at once.

The PC serves the QR panel only on loopback. The first scan exchanges the key for a cookie and redirects to a clean URL. If the PC restarts the preview, scan the new code even if the old tab is still open. The game uses a private IPv4 address, TCP 8814, a fresh session key and an HTTP-only cookie. Use trusted Wi-Fi only. HTTP is unencrypted. Anyone on that network with the current QR can play. The local service serves a fixed set of game files and has no file browsing or remote build command.

If the code times out, check for a guest network or Wi-Fi client isolation. If a VPN selects the wrong adapter, stop the preview and run `"Start Echo Heist.cmd" --address <PC-Wi-Fi-IPv4>` from Command Prompt. Run `"Phone Access.cmd" -Address <PC-Wi-Fi-IPv4>` to authorize the current Python executable, port, local address, network profile and subnet through Windows Firewall. Use the same command with `-WhatIf` first to inspect the action without making a change. Only approve the Windows administrator prompt on a trusted network. The helper refuses subnets broader than /16. The rule persists after closing the preview. To remove an old rule use `"Phone Access.cmd" -Remove -Address <old-PC-IPv4>`. After an address, network profile or interpreter change, remove the old rule and create a new one. Do not enable forwarding on your router.

## Why Unity

The game, renderer, input, animation and simulation run in Unity C#. The browser shell loads Unity's generated WebAssembly and data files. [Expo Go accepts a fixed set of native dependencies](https://docs.expo.dev/workflow/customizing/). Embedding Unity in an Expo development build would add a second native application layer and still require compiling Unity. Keep the original [Unity Web build](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-building.html) for the preview and native Unity players for distribution.

## Native release builds

Both native builds use `com.complexsource.echoheist`. For a new store build, set `$env:ECHO_BUILD_NUMBER` to an unused number above all prior builds on both platforms. The latest internal export here is build 18. The local development fallback is 13. The marketing version is configured in `game/Assets/EchoHeist/Editor/MobileBuild.cs` inside `Heist`. Confirm signing identities and store requirements at submission time. No preview files, QR or LAN permissions are added to the native apps.

### Google Play

Run `./tools/build-echo.ps1 Android` for a test APK or `./tools/build-echo.ps1 AndroidBundle` for a debug-signed test AAB. Add `-VerifyBundleOnly` to a bundle command to check an existing artifact. Include `-BundlePath <file.aab>` to check a specific export. Validation includes the signature, manifest, application ID, target API 36 or later, ARM64 and 16 KB bundle alignment.

For distribution, configure `ECHO_ANDROID_KEYSTORE` (absolute path), `ECHO_ANDROID_ALIAS`, `ECHO_ANDROID_STORE_PASSWORD` and `ECHO_ANDROID_KEY_PASSWORD` privately in the signing environment. Run `./tools/build-echo.ps1 AndroidRelease` with the upload key. The release command rejects the Android debug certificate. The signed AAB goes under `Builds/EchoHeist/AndroidRelease`. Test with a Play internal track before production. [Google target SDK requirements](https://developer.android.com/google/play/requirements/target-sdk)

### Apple App Store

On Windows run `./tools/build-echo.ps1 iOS` followed by `python tools/ios-store.py`. This checks the exported project. The existing hosted Mac workflow remains unsigned. An unsigned archive cannot be installed with TestFlight.

For a distribution export, use a Mac or macOS builder with Xcode 26 or newer, the matching Apple Distribution certificate and private key in the keychain, and an installed App Store Connect provisioning profile for this app. Transfer the Xcode export to that builder. Set `ECHO_IOS_TEAM_ID` and `ECHO_IOS_PROFILE` (the profile's exact name) in its environment. From the checkout run `python3 tools/ios-store.py --xcode /path/to/Xcode --export`. This archives Release, requests a manual App Store Connect export and verifies the IPA locally. Output goes in a fresh versioned folder under `Builds/EchoHeist/AppStore`. It never uploads. Keep keys and profiles outside version control. [Apple membership](https://developer.apple.com/help/account/membership/program-enrollment/) and [SDK requirements](https://developer.apple.com/news/upcoming-requirements/)

## Regression tests

After the dashboard shows live reload, use the project's Playwright test environment with desktop Chrome and WebKit. Run `python -B tests/phone_preview_test.py` to check simultaneous clients and reload. Add `--compile` to test failure recovery and a real Unity rebuild with disposable source files. Do not edit Unity inputs during that test because it reuses the preview import cache. Existing browser gameplay tests remain in `tests/runner_web.py`.
