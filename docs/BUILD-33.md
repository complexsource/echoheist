# Echo Heist 1.0.0 · Build 33

17 December 2026 · Private release candidate · Branch `codex/build-33-commercial-candidate` · Base `2cd75d4`

**Decision — Hold the public release.** The local Android test packages, iOS source export and private server package are available for evaluation. No production settings, accounts, releases, DNS, databases or public distribution channels were changed. No purchase, subscription, advertising, external push notification or AI integration is included.

## What to try

Open Vault Network → Practice, choose a district and select its last vault. Use Guide, then Take Control. Follow the ground marker. Move clear, dash, use the local counter or cast Echo while the marker is active. Passing an existing Echo through the marker also reflects the attack. A successful counter banks one shield. The first unanswered strike marks the courier. Another unanswered strike can inflict damage.

| District | Counter and movement | Finale |
| --- | --- | --- |
| 1–10 Neon Heights | Sidestep the tall light column, find cover or reflect. Mandatory switches and the waiting lift are protected. | The Watch joins the rooftop Warden in 10. |
| 11–20 Tideglass Bay | Swim out of a sonar circle or cast Echo while ringing a bell. | Leviathan closes in at the deep locks in 20. |
| 21–30 Ember Works | Jump a low wide blast or use an active coolant window. | The Brass King pressures the last machine in 30. |
| 31–40 Sky Gardens | Slip out of a diamond, grab a vine or time Echo just before landing. Grip input is buffered for eight ticks. | Nightwing guards the canopy in 40. |
| 41–50 Starfall Keep | Avoid a previous position, change plane or counter with Echo. A gravity input can queue for seven ticks. | The Mirror targets the courier's position 48 ticks earlier in 50. |

Movement and targeting run at 60 simulation ticks per second. The first two vaults of each district teach the warning without damaging the player. On Easy this lasts through the fifth vault. Later attacks allow less time, with a further change as collecting crystals strips a finale's three armour segments. Locks stop during transfers, respawn, protected objectives and after the last crystal. Authored custom layouts retain their original behaviour. These encounters share a deterministic system and use different telegraphs, geometry and responses.

## Work register

The 38 lines below group the requested work and earlier release dependencies. A local pass means the stated check ran on this machine or on the isolated Docker stack. It does not represent a live or device approval.

| # | Area | Result and remaining gate |
| --- | --- | --- |
| 1 | Online play | Local pass for Arena, both scores, history, rematches, simultaneous finishes, draws, disconnect, forfeit, friends, rankings, challenges, moderation and tournaments. Public activation requires approval. |
| 2 | Regional eligibility | Tested one-time declared age, server restrictions, roster expiry, revocation and private defaults. Private profile floors in the code are IN 18, CA 14, US/GB/AU 13 and unknown 18. These are product choices. Public play has separate eligibility and consent requirements. [Country review](LAUNCH-MARKETS.md) remains open. |
| 3 | Accounts and saves | Fixed simultaneous guest login deadlocks. Tested unique usernames, repeat registration, upgrades, account recovery, stale and conflicting saves, revocation and same-player restoration. Chrome and WebKit verified the same guest ID and earned credits after upgrade and restore using a simulated Google provider. Real credentials, callback and two-device checks remain. |
| 4 | Multiplayer devices | Automated two-player session, stream, score and retry tests passed. Verify actual cellular/Wi-Fi switches, backgrounding and concurrent phones. |
| 5 | Hands-on QA | Touch layouts, virtual joystick, simultaneous actions, pause and multi-district navigation passed automated checks. Test thumb reach, safe areas, audio focus, haptics and suspend/resume on Android and iOS. |
| 6 | Performance | Measured short browser frame timings, 30 restarts, allocation limits and resource reuse. Added retry delays, rate-limit handling and stale run checks. Measure cold start, memory, heat, frame pacing and battery on sustained native play. |
| 7 | Balance | 150 clean mode-specific guided runs passed. Recruit first-time and experienced players to assess difficulty, readability and enjoyment. |
| 8 | Capacity | Local Docker tests reached 32 simultaneous clients. See measurements below. Hosting limits, real network delay, abuse thresholds, alarms and sustained capacity need an authorized environment. |
| 9 | Recovery | Added and tested encrypted snapshots, authentication and a fresh-database restore tool. Supplied a six-hour systemd timer and [runbook](../tools/recovery/README.md). Installation, key escrow, offsite retention, alerts and live recovery objectives remain open. |
| 10 | Security and privacy | Local tests include MFA, admin permissions, revocation, abuse reporting, blocking, private defaults, deletion, stale tokens and synthetic data protection. Review real configuration, processor terms and final notices before launch. |
| 11 | Data cleanup | Intentionally untouched. Any future launch cleanup needs a separately authorized scope and verified recovery point. |
| 12 | Sky Gardens | Added vine grab buffering, landing assist, arcing transitions and aerial counters. Retained authored garden routes. |
| 13 | Starfall Keep | Added queued gravity flips, orbital transitions, camera lead and delayed targeting. Retained authored space routes. |
| 14 | Neon Heights | Added beam hazards, Echo counters and protection for mandatory interactions. Kept alternate routes, switches and existing timers. |
| 15 | Finale encounters | Five animated sentinels tested at vaults 10, 20, 30, 40 and 50. Shared armour design with district-specific behaviour. |
| 16 | Layouts | Audited 50 existing routes and all pickups, recovery and progression. Updated mechanics across all 50. Existing geometry and target times remain. This is not a replacement of all 50 maps. |
| 17 | Enemies | New targeting and counters supplement existing patrols, reef threats, machinery, garden and orbital encounters. |
| 18 | Echo | Cast during a warning or lead a replay through the mark. Seven new awards include two for using the counter. No effect on older replay rules. |
| 19 | Character and effects | Added take-off and landing continuity, glide and orbit movement, animated sentinels, marker effects, footstep variation, audio, haptic events and status cues. Physical feedback awaits device review. |
| 20 | Story | Added district completion messages and guidance within the campaign. Existing opening and ending remain. No new full cinematic sequence. |
| 21 | Rewards | Expanded the achievement pages from 24 to 31 badges. First unlocks pay 15 credits each. Verified repeat-entry and duplicate safeguards. |
| 22 | Daily and season | Added three rotating goals, preserving the previous day's saved pool on upgrade. Tested the existing weekly relay, season, rewards and admin event pipeline. No live event was scheduled. |
| 23 | Accessibility | Text status and distinct marker shapes accompany colour and sound. Reduced effects, camera, handedness and adjustable touch settings remain. Real accessibility and assistive-technology review is outstanding. |
| 24 | Languages | Automatic and manual English, French and Spanish navigation and selected warning text. French Canadian and Spanish navigation tests passed. Remaining dialogue, legal text and other untranslated surfaces default to English and need native-language review. |
| 25 | Apple developer account | Requires owner membership and App Store Connect team access. No enrollment made. |
| 26 | Google Play developer account | Verify identity, application ownership, signing and eligible tracks in Play Console. No account changes. |
| 27 | Android signing | Added upload certificate and release configuration guards. Test key verified. Production upload key and trusted fingerprint required. |
| 28 | Apple signing | Checked project identity, signing configuration, haptic source and privacy manifest. Requires Apple Distribution identity, team and provisioning profile. |
| 29 | iOS binary | Unity Xcode export validated and archived as source. A provisioned Mac must build, sign and check the IPA. No Build 33 IPA exists. |
| 30 | Android binary | APK and AAB built and verified with test credentials. Produce and validate a separate upload-signed AAB for distribution. |
| 31 | TestFlight | Awaiting signed archive and authorized Apple account. No upload. |
| 32 | Play testing tracks | Pending console access, approved signing, applicable testing cohort and authorization. No upload. |
| 33 | Screenshots | Captured 19 Unity web screens at 1920×1080 and 2868×1320, including 5 finale shots at 1920×1080. Replace or confirm against final native screens, including supported tablet families. |
| 34 | Promo | Feature image, title card and 20-second gameplay trailer rendered and checked. The private press kit passed all 21 image dimensions and a 600-frame audio/video decode. Final brand and rights review required. |
| 35 | Listing | [English copy, keywords, category, localized short copy and review path](STORE-33.md) drafted. |
| 36 | Privacy and ratings | [Disclosure worksheet](STORE-33.md) prepared. Complete declarations from signed binary, actual services and console questionnaires. Resolve iOS login requirements before review. |
| 37 | Publisher | CXSOURCE and echoheist@cxsource.tech used. Confirm legal publisher identity, territory rights, support ownership and notices. |
| 38 | Submission | Blocked until preceding release gates are met and the owner authorizes publication separately. |

## Evidence

- Final package SHA-256 `af08d7d9a24f8d23c9630119a67918cffb743081dda16f9666f258d796740715`. Release identifiers are player `a0e9a87a2b8873fefc87`, server `fa6d8831715545101375`, rules 11. Both tracked runtime ZIPs matched every packed file against the final deployment ZIP. The earlier local server export lacks the concurrent login fix. Only use Delivery.
- The [150-run ledger](BUILD-33-ROUTES.csv) uses difficulties 0 Easy, 1 Normal and 2 Expert. Each route collected every crystal with zero hits, three stars and the same score as its rules 10 comparison. A contract is a separate objective and need not be completed by the fastest guide. Tests cover 632 individual pickups, 250 objectives, 164 room recoveries, 550 daily combinations, 50 weekly schedules and 4,800 control edits. The 196,800 seeded stress frames and the 180,000 randomized tick loop reported zero managed allocations inside the measured loops.
- Exported Chrome Unity guide results matched all 50 Normal simulation scores. Under simultaneous Android compilation, one long run timed out at vault 28. The repeat covered 21–50. WebKit passed all district tabs, maps, previews and guide navigation after a separate timeout under load. Tests used desktop browsers and mobile viewports. No device or simulator performance result is implied.
- Chrome on desktop Intel graphics at 1688×780 yielded a 16.7 ms median and 17.2 ms p95 over 319 frames. Battery saver gave 33.4 ms median and 33.9 ms p95 over 159 frames. Each sample lasted about 5.3 seconds. Thirty vault starts and restarts across the ten rooftop levels had a 67 ms median and 130 ms maximum restart. Tracked surviving buffers were reused after idle. These checks cannot establish total memory or battery use on phones.
- The original load run reproduced a MariaDB deadlock with eight simultaneous new sessions. The fix creates or updates the control row under the player lock before checking suspension and only locks an existing guest registration. Denial rolls back the transaction. Unique indexes and a bounded retry arbitrate first claims. The corrected package passed 1,425 mixed calls and 80 parallel registration calls, including concurrent requests for the same proof and username. Each device had four save revisions, repeated check-ins and verified campaign submissions. The 32-client step handled 800 requests at 136.7 requests/s, p95 520.3 ms, max 1,210.8 ms. This stress burst is not a sustainable capacity claim.
- Isolated Node 24.24.0 with one CPU and 1 GiB, plus a separate MariaDB 11.4 container. The final release gate passed with zero C# build warnings or errors. The 24-read check at concurrency four recorded a 30.4 ms p95. An earlier run under host contention reached 809.8 ms. Memory snapshots varied with workload. The final integration run ended at 355.7 MiB. The final Git deployment build passed eight-client same-revision conflict, privacy, device link and daily contention checks, with 128 loopback reads at a 51.9 ms p95. Both Chrome and WebKit exercised Content Studio editing and empty state. This was not a manual audit of each admin screen.
- Android ARM64 APK and test AAB use com.complexsource.echoheist, version 1.0.0 (33), target 36. Checked the APK signature and ZIP alignment, both sets of five ELF libraries, bundletool validation, manifest, 16 KB bundle config and AAB signature. No store upload certificate was used.

## Reproduce and promote safely

Use Unity 6000.3.18f1. The following examples are for an isolated workstation with the project dependencies, Linux Docker, Node 24 and the existing .NET toolchains installed. Use a new candidate name for every export.

```powershell
./tools/export-candidate.ps1 -Candidate RC33Check -BuildNumber 33 -Platforms WebGL,Android,AndroidBundle,iOS
python tools/ios-store.py --xcode Builds/Release100/RC33Check/EchoHeist/iOS/Xcode
python -B tests/release_gate.py --staging
$env:ECHO_TEST_TAPES="$pwd/Builds/QualificationTapes"
New-Item -ItemType Directory -Force -Path $env:ECHO_TEST_TAPES
dotnet run --project tests/Runner.Tests -c Release
python -B hosting/tests/linux.py --repo --capacity-only
```

For a new private press review kit, capture the exported web game in Chrome on loopback using tests/runner_web.py with --capture-store. Use --wide and --finales in separate passes. Review the captures and edit the trailer before running `python tools/press.py --ffmpeg PATH_TO_FFMPEG path/to/new-press.zip`. It validates the expected dimensions and decoded trailer and takes only the named media and review documents.

The staging test consumes a clean Git hosting tree. For a specific server artifact substitute `--package path/to/private.zip` for `--staging` in the release gate. For simulated Google browser tests set ECHO_PLAYER_ENGINES to `chrome webkit` and run the Linux test with `--google-player` instead of `--capacity-only`. The stub is loaded only in disposable test containers.

Production Android requires ECHO_ANDROID_KEYSTORE, ECHO_ANDROID_ALIAS, ECHO_ANDROID_STORE_PASSWORD, ECHO_ANDROID_KEY_PASSWORD and an independently verified ECHO_UPLOAD_SHA256. Run export-candidate.ps1 with AndroidRelease and a fresh candidate. Use `python tools/check-android.py APK AAB --build 33 --android PATH_TO_UNITY_ANDROIDPLAYER`. Add `--test` only for a matching debug-signed APK and bundle. On an authorized Mac, tools/ios-store.py --export checks the SDK, profile and signed archive. It expects ECHO_IOS_TEAM_ID and ECHO_IOS_PROFILE in the signing environment.

**Compatibility** — The hosted mobile exports target the existing API hostname. Use isolated test accounts only after the matching server is approved and available. Do not replace a phone's only save. The Build 32 service does not provide rules 11 online support. Upgrading the service can require older native clients to update before cloud writes and competition. Deploy the matching web player and verifier together, after preparing compatible phone builds, a verified backup and a maintenance plan. Preserve historical scores under their original rules. Do not re-label queued runs, mix leaderboard versions or discard device data. Keep the previous matched server and player for coordinated rollback. Validate saves and eligibility before re-opening online writes. No automatic rollback of player tables.
