# Reactor Zero build report

## Version 0.2.0 • 10 December 2026

The ten-level campaign uses one Unity 6000.3.18f1 C# project. The 3D station uses a tilted perspective camera, modular deck meshes, vertex shading and proximity lighting. The gameplay layer runs the original fixed 30 Hz simulation, with additional rules for the timed gates, moving ferry and second patrol. Progress is local to the device. Each chamber contributes its best score once.

### Replay and scoring checks

Ran `dotnet run --project tests/Simulation.Tests -c Release`. All ten authored routes finished with zero hits and three stars at 17, 30, 60 and 144 simulated FPS. The suite compares the two recorded paths at every tick, reproduces the recording through the verifier and checks gate timing, both ferry directions, time penalties for retries, personal-best retention and assisted-run exclusions. The original golden replay retained its 300-tick digest.

| Chamber | Active ticks | Points |
| --- | ---: | ---: |
| Reactor Zero | 300 | 4,000 |
| Split Circuit | 359 | 3,941 |
| Switchback | 459 | 3,841 |
| Pulse Lock | 314 | 3,986 |
| Sky Ferry | 382 | 3,918 |
| Crossfire | 330 | 3,970 |
| Sidewinder | 474 | 3,826 |
| Deep Transfer | 424 | 3,876 |
| Double Shift | 420 | 3,880 |
| Event Horizon | 462 | 3,838 |

The reference clears total 39,076 points and 30 stars. The installed game starts with zero saved points on a fresh profile.

### Browser player

[Play Reactor Zero](https://complexsource.github.io/echoheist/reactor-zero/) on GitHub Pages. Unity produced the 3D WebAssembly player from the same scene and rules as the native builds. The web selector opens all ten chambers immediately. The native players retain their progressive unlocks. The seven served files at Pages commit `b1329b9` matched the local build byte for byte. Together they total about 4.86 MB.

- The mobile WebKit test on Windows selected each chamber by touch and completed all ten examples. Each finished at the tick count above with zero hits. The Windows WebKit test browser lacks Web Audio, so this run also checked the silent fallback.
- Chrome with mobile touch emulation completed the first and last examples. Additional checks covered simultaneous steering and dash, pause and the portrait prompt after rotation.
- On the public site, a simulated touch playthrough of Reactor Zero locked both plates in order, returned the core in 385 ticks and earned 3,915 points with three stars. The replay reproduced the same final state digest. Reloading the site preserved the record.
- No physical iPhone or native Safari session was used for these checks. This browser release involves no Apple signing or TestFlight upload.

### Native player and mobile builds

The Windows Unity QA player ran the full first example through its regular update loop, replayed a recorded clear and compared the digest, then exercised the level progression and saved scores with the ten authored solutions. Each chamber unlocked in sequence, the saved scores loaded correctly, and the example left the new profile at zero points. An isolated QA profile kept the test scores separate from player progress. The final player exited normally. The first playthrough and all ten level previews are in `Builds/ReactorZero-3D.mp4`. The Windows player is `Builds/Windows3D/ReactorZero.exe`.

| Check | Result |
| --- | --- |
| Android APK | Built `Builds/Android/ReactorZero-3D.apk` with `tools/build-android.ps1` and the user-folder Unity install. Version 0.2.0, code 2, ARM64, minimum API 26 and target API 36. |
| Android signing | SDK apksigner verified the Android Debug certificate and v2 signature. |
| Android phone | ADB enumerated zero Android devices. Physical install, input and performance checks remain pending. |
| iOS export | `tools/export-ios.ps1` produced the 0.2.0 build 1 Xcode project on Windows. The exported project is packaged at `Builds/iOS/0.2.0/ReactorZero-Xcode.tgz`. |
| iOS archive | [GitHub Actions run 48391682128](https://github.com/complexsource/echoheist/actions/runs/48391682128) succeeded on macOS 26 with Xcode 26.6 (17F113) and iPhoneOS SDK 26.5. The first attempt compiled successfully and stopped on an incorrect argument order in the architecture check. The corrected run passed the check and packaged the archive. The downloaded artifact digest matched GitHub. Both the game executable and UnityFramework are ARM64. |
| iOS signing | `Builds/iOS/0.2.0/ReactorZero-xcarchive.tgz` contains an unsigned device archive. The signing and provisioning checks confirmed no embedded profile or app signature. TestFlight awaits distribution signing and Apple Developer Program access. |
| iPhone | Physical installation, touch, backgrounding and performance checks remain pending. |

Both mobile packages contain the playable Unity scene and the IL2CPP metadata entries for all ten chambers. The next verification step is the physical phone checklist below. The reference image for the ten chambers is `Builds/Campaign-QA/all-levels.png`.

Android APK SHA-256 `47a9a3488d8cc36fac176f7f2a012bb7a9a139fde4c1786ac97b17737faebbec`.

Xcode input SHA-256 `8af913ea99a21d626aa83fa106a89464dc6d0effb78077cfb23ae8f83a7463d2`.

Unsigned archive SHA-256 `a6d9c9f9e11adb07c37acb8d442cd857fac868e856856419ba3d8e1fd2869254`, 45,161,318 bytes.

## Version 0.1.0 • Milestone 1 history

Checked on 9 December 2026. The Android build, iOS export and Windows playtest use the same Reactor Zero scene and C# rules, Unity 6000.3.18f1 (5ebeb53e4c07) and version 0.1.0. The mobile development identifier is `com.complexsource.echoheist.prototype`.

## Gameplay

| Check | Result |
| --- | --- |
| HTML reference | Played the supplied example in Chrome. Both plates activated and the runner extracted with zero hits. |
| G01 Native three-run mission | Clicked **Watch example** from the briefing in the Windows Unity player. The game logged extraction at 300 active ticks (10.00 seconds) and zero hits. Its score screen showed both echoes holding their plates. The separate capture build recorded the same scene from briefing to extraction. Local video at `Builds/ReactorZero-playthrough.mp4`. |
| G02 Both echoes | The test runner compares both replays against their original positions tick by tick, checks early-lock final holds, checks plate overlap and verifies safe gate closure and blocked dashes. Passed. |
| G03 Failure and reset | Invalid lock, drone hit, dash avoidance, automatic lock on the final tick, timeout, retry and restart passed in the shared rules. Play again reset the native game to its briefing. The Windows player paused on focus loss. The manual timeout and retry check was interrupted. |
| G04 Golden replay | The committed input fixture and 17, 30, 60 and 144 FPS schedules reproduced the same extraction and digest. The independently running native player logged that digest. |
| B01 Clean checkout | A local Git clone with fresh Unity caches imported and built the scene using the pinned editor. Its .NET 10.0.404 test assembly also passed when run directly with the .NET host. |
| M01–M03 Mobile interaction and performance | Physical phone input, safe areas, app suspension, offline device play and frame-time measurements remain pending on each platform. |

Final state SHA-256 `7f11ee34212a835fc1fc9c0ea2705db3620e25e7f35a6d44c32579b871e195b1`.

## Android

| Check | Result |
| --- | --- |
| Built | `Builds/Android/ReactorZero-dev.apk`, 19,585,661 bytes. ARM64, minimum API 26, target API 36. Unity's Android tools identified the UnityPlayerActivity launcher. Log at `Builds/Android/unity-AndroidDev.log`. |
| Signed | Android SDK apksigner verified APK Signature Scheme v2 with the Android Debug certificate. The production AAB has a separate signing entry point. |
| Physical phone | ADB listed zero Android devices. Installation and physical play are pending. |

APK SHA-256 `47edabeb41d9b13ed1c4b11ed5a375b98c2b1424f7783310adef66403331f540`.

The working Windows Unity editor is under `%LOCALAPPDATA%/ReactorZero/Unity/6000.3.18f1/Editor`. Its Android toolchain includes Build Tools 36.0.0, NDK r27c (27.2.12479018), OpenJDK 17.0.18 and Gradle 9.1.0. The project README includes the command that selects this installation.

## iOS

| Check | Result |
| --- | --- |
| Xcode export | Unity's iOS module exported the IL2CPP project on Windows. The compressed export contains the Xcode project, generated C++, Apple Silicon build tools and opaque 1024×1024 marketing icon. Files at `Builds/iOS/ReactorZero-Xcode.tgz` and `Builds/iOS/Xcode`. Log at `Builds/iOS/unity-ios-final.log`. |
| Device archive | Passed on GitHub's standard Apple Silicon macOS 26 runner using Xcode 26.6 (17F113) and the iPhoneOS 26.5 SDK. Xcode reported **ARCHIVE SUCCEEDED**. Downloaded the build, matched GitHub's artifact digest, and inspected both the app executable and UnityFramework as ARM64 device binaries. The verified local archive is `Builds/iOS/ReactorZero-xcarchive.tgz`. [Build run and logs](https://github.com/complexsource/echoheist/actions/runs/48156488183) |
| Signing and TestFlight | The archived app has no embedded provisioning profile or app signature resource. No signed IPA or TestFlight build was produced. The account owner reported a free Apple Account. TestFlight requires Apple Developer Program membership. [Apple membership](https://developer.apple.com/programs/whats-included/) |
| Physical phone | Windows detected the connected Apple iPhone. A signed build has yet to be installed or played on it. |

Xcode export SHA-256 `8f34660815ac049f3c120644c0c71a011afd5db40dd4b77e53fe1112fe57f75c`.

Unsigned device archive SHA-256 `d921d4b57a38b0e5dd69824bf1a6d406848e70dcd3b22db06c895bf0ba761c80`, 44,413,501 bytes. The source is public on GitHub by the owner's choice. The Xcode input remains in a collaborator-only draft release. The live builder used GitHub Actions. Unity Build Automation configuration instructions are in the README, pending selection of a Unity Cloud project.

## Windows playtest evidence

Launch `Builds/Windows-Playable/ReactorZero.exe` from its directory. The Windows copy provides the same scene and controls for local review. The playthrough video came from a separate QA player with an in-engine frame recorder. It invokes the regular Watch example route and keeps recording when the window loses focus. The recorder wrote all 396 frames and the extraction digest before an abnormal process exit during shutdown. The decoded recording was checked at the briefing, both echo confirmations, open gate and score screen. `Builds/native-player-score.txt` contains the independent interactive player's result.

## Physical phone checklist

- Launch in airplane mode. Check portrait layout, text and controls around the safe area.
- Reach Plate A and lock early. On Run 2, watch Echo 1 from entry and lock on Plate B. On Run 3, verify both echoes hold their plates, cross the gate, recover the core and return to extraction.
- Hold the movement stick while tapping Dash with a second finger. Check cooldown feedback, contextual Lock and pause.
- Force a timeout and retry. Confirm earlier echoes remain active. Restart the mission and check that the timer, hits and recordings reset.
- Background with a finger down. Resume and check that the timer was paused and movement is neutral.
- Record device model, OS, build hash, active time, hits, median and 95th percentile frame time and a capture of the run.
