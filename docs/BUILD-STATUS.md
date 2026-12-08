# Reactor Zero Milestone 1 build status

Verified on 8 December 2026 using Windows and .NET SDK 10.0.404. Unity is pinned to **6000.3.18f1** (revision `5ebeb53e4c07`). The workspace started with the handoff files and had no existing project or Git checkout. The development application ID on both targets is `com.shadowpartner.reactorzero.dev`.

## Windows setup update — 9 December 2026

Unity Hub sees Unity 6000.6.12f1 with an active Unity Personal entitlement and Windows Standalone support. Android Build Support is absent. Reactor Zero remains pinned to Unity 6000.3.18f1 LTS. The compatibility import with 6000.6.12f1 ran from a temporary copy and exposed a nonexistent legacy input package entry, which was removed from the manifest and lockfile. The second batch import completed with exit code 0 on 6000.6.12f1. The local import log is in `Builds/unity-6000.6-import.log`.

## Implemented

- Unity portrait mission scene with briefing, watchable example, three runs, pause, retry and restart, results, keyboard input, analog touch input with separate Dash ownership, safe-area layout, synthesized sound and optional haptics.
- A 30 Hz integer simulation with the 600-tick segment limit, a seeded triangular patrol, collision sweeps, dash cooldown, valid early or final-tick lock, echo trace playback, gate occupancy, core pickup and extraction.
- Versioned replay verification using input frames and segment boundaries. Each trace begins at the entry pose on tick zero. Post-tick poses use the same tick numbers when replayed. Earlier locked segments survive retry. Timed-out and manually retried attempts count toward active time and hits.
- Android development APK and signed release AAB build entry points. macOS iOS export and unsigned Xcode archive entry points, with a manually dispatched self-hosted runner workflow.

## Prototype and echo verification

| Check | Evidence |
| --- | --- |
| HTML prototype | Played the supplied example through its capture interface in Chrome headless. Both plates activated, the core was returned to entry, and the prototype reached `won` with zero hits. Run 3 reached the clear at prototype frame 173. |
| G01 Native playthrough | Pending Unity import and native scene play. |
| G02 Both echoes and gate | Passed in the shared rules. Compared poses tick by tick to the original recorded runs, checked final pose holds, plate overlap, threshold hold and closed-gate dash collision. |
| G03 Failure and reset | Passed headless checks for invalid lock, timeout, automatic lock at tick 600, drone contact, dash avoidance, retry and full restart. A separate replay check reproduces timeout and manual retry boundaries. Native smoke pending. |
| G04 Golden replay | Passed with the committed inputs and across 17, 30, 60 and 144 FPS headless frame schedules. Extracted in **300 active ticks (10.00 s)** with **0 hits**. These schedules exercise the fixed-tick clock. Native frame-rate verification is pending. |
| B01 Clean import | Unity scene, project version, package lock and asset metadata are included. The staged source passed the headless check from a clean folder. Clean Unity import and Editor Play are pending. |
| M01–M03 Phone QA | Touch, safe areas, background/resume, offline play and frame timing pending on both phones. |

State SHA-256 `7f11ee34212a835fc1fc9c0ea2705db3620e25e7f35a6d44c32579b871e195b1`.

## Android APK

On 9 December 2026, Unity 6000.3.18f1 was confirmed at the Unity Hub install path. The bundled SDK has build tools 36.0.0 and Android platforms 34–36. The NDK is r27c (27.2.12479018) and OpenJDK is 17.0.18+8.

The first Android build compiled the project but did not produce an APK. Unity logged that `UnityEditor.Android.Extensions.dll` could not be registered and then logged `Build target 'Android' not supported` during postprocessing. The build entry points now require the Android extension and check that the requested artifact exists before reporting success. The diagnostic log is `Builds/Android/unity-AndroidDev-incomplete-module.log`. The repair installer paused when it could not replace the existing Android Support directory. ADB was stopped and the SDK, NDK and OpenJDK were backed up. Retry still failed. Windows ACLs gave the session read-only access to the editor under Program Files, and Unity CLI reported that Windows could not grant installation permissions.

The retry loop was resolved by installing Android and iOS Build Support into a separate Unity 6000.3.18f1 editor copy under `%LOCALAPPDATA%/ReactorZero/Unity` and restoring the SDK, NDK and OpenJDK from backup. The Program Files install was left in place. The development build succeeded with Gradle 9.1.0 and Android Gradle Plugin 9.0.0. The artifact is `Builds/Android/ReactorZero-dev.apk` (15,852,334 bytes), package `com.shadowpartner.reactorzero.dev`, ARM64, minimum API 26, target API 36. SHA-256 `9370ee6c608760e85ca431885cf5163e705f6aef0258cb52941d742404fcb595`.

## Android signing

The Android Debug certificate signed the development APK. Android SDK 36.0.0 apksigner verified its APK Signature Scheme v2 signature. Production signing requires the authorized app ID and keystore.

## Android physical play

Pending. The bundled `adb devices -l` returned no attached devices. Record device model, OS, build digest, install and extraction results once available.

## iOS Xcode export

Unity 6000.3.18f1 with iOS Build Support successfully generated the Xcode project on Windows. The export is at `Builds/iOS/Xcode/Unity-iPhone.xcodeproj` and the log is `Builds/iOS/unity-windows-export.log`. The complete export was packaged as `Builds/iOS/ReactorZero-Xcode.tgz` and verified to contain the Xcode project. The macOS runner definition is ready. No accessible Mac or registered compatible runner was available to archive the project.

## iOS archive and signing

Pending. The macOS lane checks Xcode availability, exports the project and requests an unsigned device archive. A signed archive requires an authorized Apple Developer team, bundle ID and provisioning. No archive or signature was produced.

## iPhone physical play

Windows detected a physical Apple iPhone over USB on 9 December 2026. Pending archive, signing, install and play.

## Manual playthrough checklist

Repeat on Android and iPhone. Record device model, OS, artifact or archive digest, Unity and SDK versions, and a capture if available.

- Launch in airplane mode. Check portrait orientation, text legibility and controls at the safe-area edges.
- Start from the briefing. Reach Plate A and lock early. Start Run 2 and watch Echo 1 depart entry and hold A. Reach Plate B and lock. On Run 3, confirm both depart entry at the start and hold their respective plates.
- Cross on the open indicator, pick up the core, and return to extraction. Record results and check the hit and active-time counts.
- Drag continuously while tapping Dash with a second finger. Check cooldown feedback, contextual Lock and pause controls.
- Spend a segment away from its plate to force timeout. Retry and confirm earlier echoes are retained. Restart the mission and confirm all echoes and counters reset.
- Background with the stick held. Resume, confirm the pause remains active, then resume and check that movement starts neutral.
- Profile a complete three-run mission on each baseline phone and record median and 95th percentile frame times, alongside any stalls.
