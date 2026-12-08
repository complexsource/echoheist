# Reactor Zero Milestone 1 build report

Checked on 9 December 2026. The Android build, iOS export and Windows playtest use the same Reactor Zero scene and C# rules, Unity 6000.3.18f1 (5ebeb53e4c07) and version 0.1.0. The mobile development identifier is `com.shadowpartner.reactorzero.dev`.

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
| Device archive | GitHub accepted the draft export and queued the [unsigned macOS archive](https://github.com/complexsource/shadowpartner/actions/runs/48156488183). |
| Signing and TestFlight | No Apple signing identity or App Store provisioning profile is configured. The account owner reported a free Apple Account. TestFlight requires Apple Developer Program membership. |
| Physical phone | Windows detected the connected Apple iPhone. A signed build has yet to be installed or played on it. |

Xcode export SHA-256 `8f34660815ac049f3c120644c0c71a011afd5db40dd4b77e53fe1112fe57f75c`.

## Windows playtest evidence

Launch `Builds/Windows-Playable/ReactorZero.exe` from its directory. The Windows copy provides the same scene and controls for local review. The playthrough video came from a separate QA player with an in-engine frame recorder. It invokes the regular Watch example route and keeps recording when the window loses focus. The recorder wrote all 396 frames and the extraction digest before an abnormal process exit during shutdown. The decoded recording was checked at the briefing, both echo confirmations, open gate and score screen. `Builds/native-player-score.txt` contains the independent interactive player's result.

## Physical phone checklist

- Launch in airplane mode. Check portrait layout, text and controls around the safe area.
- Reach Plate A and lock early. On Run 2, watch Echo 1 from entry and lock on Plate B. On Run 3, verify both echoes hold their plates, cross the gate, recover the core and return to extraction.
- Hold the movement stick while tapping Dash with a second finger. Check cooldown feedback, contextual Lock and pause.
- Force a timeout and retry. Confirm earlier echoes remain active. Restart the mission and check that the timer, hits and recordings reset.
- Background with a finger down. Resume and check that the timer was paused and movement is neutral.
- Record device model, OS, build hash, active time, hits, median and 95th percentile frame time and a capture of the run.
