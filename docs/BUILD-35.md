# Echo Heist 1.0.0 · Build 35

Private gameplay review on 18 December 2026. Based on Build 34 at 1709fff. Branch `codex/build-35-gameplay-evolution`. The Unity client and the hosting verifier use rules 13. Keep the existing live site and its player records on their deployed version until a coordinated release is approved.

## Where to start playing

Open Vault Network, choose Practice and select a district. Practice opens every stage for testing without spending campaign lives. Guide shows a successful route. Take Control switches to player input. Use Campaign to earn progress and record a personal best.

1. Try vault 35. Watch the scout trace its target. Step on the nest, cast Echo and move to the other switch while the double distracts the owl.
2. Try vault 40. Draw a dive, answer the bells and turn the wind against Nightwing. Move off the target as each seal breaks.
3. Try vault 44. Step on the first pad. Leave it for the receiver as the delayed shadow arrives behind you. The time lens slows the local mechanism while the run clock continues.
4. In a passage with a secret entrance, hold Down and back toward the entrance for 0.2 seconds before the first pickup. Jump or swim for the relic. Follow the gold arch back. One gallery is available per campaign vault.
5. Finish a campaign run. In Records, use **Best** to watch the fastest locally recorded run for that vault and difficulty. A cloud score alone cannot reconstruct a missing local recording. A score row may represent a different, higher-scoring run.

## What changed

All 50 vaults now include authored challenge passages. Neon Heights has one to three after the rooftop. The other four districts pair each crossing with a passage before transfer. The game retains the original playable approaches, motion system, rigs and district assets. It adds moving surfaces, timed machines, delayed doubles, risk routes, new attack cues and rewards. It reuses mechanics across different layouts. A hunter dive, for example, locks a target and opens the gate after a successful dodge. It does not simulate a destructible seedpod and updraft for every dive. This is a design adaptation of the review, with shared geometry and visual components.

The [catalogue](../hosting/catalogue.mjs) lists each of the 186 named encounters with its objective, threat, power and boss phase. The [route report](BUILD-35-ROUTES.csv) has a row per stage and difficulty. Modes 0, 1 and 2 mean Easy, Normal and Expert. Divide guide frames by 60 for seconds.

| District | Main decisions | Three finale stages | Previous median | Current median |
| --- | --- | --- | ---: | ---: |
| Neon Heights | Draw away guards, carry batteries, ride the train, control lifts | 10 · Evade the watchdog, synchronize alarms, reflect the Watch | 32.8 s | 40.7 s |
| Tideglass Bay | Adjust depth, divert flow, ring sonar bells, cross moving water | 20 · Lure a wave, dive under the breach, answer Leviathan's chord | 21.1 s | 36.3 s |
| Ember Works | Time pistons, bait a strike, slide, cool the forge | 30 · Vent the armour, break the hammer, quench the Brass King | 14.9 s | 29.6 s |
| Sky Gardens | Choose releases, lure scouts, navigate wind and living platforms | 40 · Draw Nightwing's dive, reverse the bells, redirect the gale | 15.8 s | 29.8 s |
| Starfall Keep | Reconcile shadow timing, polarity, light windows and reflections | 50 · Hold with a shadow, reflect the clock hand, synchronize the Mirror | 17.5 s | 31.4 s |

Times compare successful Normal guide tapes with [Build 34](BUILD-34-ROUTES.csv). They measure deterministic route duration. Human discovery time, perceived difficulty and enjoyment remain open questions.

### Powers and Echo

The review lists seven pickups. Current Burst and Frost Core round out the requested nine. One power is available at a time. Pickups use the existing controls. A local retry restores the opportunity to collect the power. Progress through a gate, entering a new passage or retrying clears active effects.

| Pickup | Action and limit |
| --- | --- |
| Slipstream | Run forward for up to two seconds at 494 units/s on land. Braking ends it. |
| Petal Leap | Tap Jump again in the air. One extra leap, lost on landing. |
| Guard Shell | Absorb a single passage hit within eight seconds. The timer keeps running. |
| Light Veil | Approach the station to hide from its scanner for three seconds. Dash cancels concealment. |
| Time Lens | Approaching the machine halves its local tick rate for two seconds. Rivals and the run clock keep full speed. |
| Gravity Pin | Press Up near the station to stop the local mechanism for four seconds. |
| Echo Anchor | Cast Echo to hold the double in place for three seconds. Critical pressure pads also accept a station cast. |
| Current Burst | Dash once for 0.24 seconds with a short window of hazard suppression. |
| Frost Core | Dash to cool a mechanism for 3.6 seconds or cast Echo on a cooling station for four seconds. |

The seven tracked Echo interactions are holding a switch, luring a target, rewinding a bridge, ringing a resonator, cooling a mechanism, reversing wind and reflecting a beam. Delayed shadows use input history. The simulation controls the warnings and collisions. Moving parts and the player share a clock on both the device and the replay verifier.

A passage gate pays 100 points, or 250 for a boss seal. A high crossing pays 75. A gallery pays 425 and the first recorded qualifying discovery earns 60 credits. Per-run masks prevent repeated awards on recovery. Defeating the boss and earning five mastery marks per vault on average unlocks a district look. Stars, caches, contracts and relics contribute. Neon Fox, Pearl Diver, Cinder Knight, Nightwing and Eclipse are cosmetic colour treatments on the existing character. The intro and ending use animated overlays, seal marks and story text. The existing achievements, weekly missions, daily objectives and relay now use the expanded play routes.

The same directional controls, Jump, Dash and Echo drive the new encounters. Captured targets, moving signal fronts, station highlights and a charge meter show timing. Existing effects, sound and haptics are layered with chimes, impact cues, seal pitches and temporary music ducking during marked attacks. The base animation set and music remain in use.

## Data and release safeguards

- The campaign catalogue supplies permanent linear IDs, district grouping, target time, finale flag and ordered encounters. Preserve the 1–50 IDs and previously shipped encounter order. Each room ID is the level number plus its one-based position. Reordering existing encounters requires analytics migration and a rules change.
- Rules 13 keep the 60 Hz input format with a 14,400-tick ceiling. Scores are checked by replaying inputs in shared C#. The old rule-12 tapes still replay under their original rules. The leaderboard season changed from 6 to 7. Old scores are archived locally and stay separate from new races. Avoid mixing live tournaments and incompatible rule revisions.
- The first 50 legacy flags and score slots retain their positions. New per-vault fields and slots extend storage. Keep the old save during rollout. Unsupported online rules fail closed. The API enforces the rules header and save revisions. Back up and rehearse recovery separately before any live release.
- The dashboard reads the generated catalogue for configured vaults and analytics. Opted-in gameplay events use the existing measurement schema. A zone of 65 plus the zero-based passage index identifies room entry, exit, hits, first power, balcony and relic activity. Counts measure events. One player can generate several events. No destructive migration is required. Never infer that someone who disabled analytics abandoned a run.
- Existing editor courses retain their own geometry and win condition. The first ten edited courses use roof-only input proofs from `hosting/verifier/FieldEdits.txt`. A campaign tape which runs past an edited goal is rejected. The dashboard can still publish supported layouts. New objectives, assets, physics and new power definitions require coordinated game and verifier releases.
- A disposable 106-stage simulation extended a completed 50-vault save with eight additional seven-stage test districts in reversed display order. It recorded and restored 56 new clears and checked the old scores. A separate storage test checked 354 difficulty slots across 118 IDs. Only the first 50 are production content. Art, audio, recipes, names and reward definitions for a sixth district still need authoring. Review SQL widths and analytics bounds before increasing the supported player-facing count. Keep dated rotations pinned to the first 50 until a separately versioned schedule ships.

## Verification

| Area | Evidence |
| --- | --- |
| Routes | 150/150 clears with three stars, every crystal, zero hits and correct receipts on the difficulty-specific input tapes. 186 passage restores, 15 boss seals, 50 gallery return paths, 35 action types, all nine powers and seven Echo flags. |
| Continuity | 50 archived rules-12 guides, earlier regression tapes, save upgrade and archive tests, 550 daily cases and 50 weekly schedules with 150 legs. |
| Performance | The measured simulation loops reported zero managed allocations over 196,800 seeded stress frames and a separate 180,000 randomized ticks. This excludes rendering, asset loading, platform audio and GPU cost. |
| Interactive Unity WebGL | Browser-driven inputs in Chrome and WebKit. A first-stage playthrough reached the next vault, opened Records and replayed the saved best with the earned score. Simultaneous joystick and Echo input, pause and home worked across five district entries. Tideglass checks covered the kick, diagonal rise, buoyancy, dive and gate-side sonar. The foundry check waited at the locked gate, called the drone, activated the cooling jet and reached the next platform. Tea Lanterns used touch Echo, vines and jumps. The level 35 test took control, lured the owl and crossed the passage. Guides 40 and 44 matched the expected finish scores. Chrome and Linux WebKit reported the expected garden audio buffers. |
| Online | The locally packaged WASM verified 50 campaign scores, 40 edited district layouts, ten edited rooftop proofs, Arena completions, partial runs and invalid input rejection. The packaged app ran in disposable Linux/Node and MariaDB containers. Dashboard checks used Chrome and WebKit. Guest, simulated identity provider, privacy, admin MFA, consent, version checks, saves, content revisions, rewards, standings, tournaments, duels and account deletion used synthetic records. An encrypted backup restored all 61 tables and rejected corruption. |
| Exports | Unity WebGL, Android arm64 APK with verified Android Debug signature, and a validated iOS Xcode export for com.complexsource.echoheist 1.0.0 (35). No signed IPA or store archive. |

### Reproducing the checks

Run commands from the repository root. Use the existing project SDKs, Unity 6000.3.18f1, Docker, Playwright and a disposable testing environment. Keep the verifier and Unity source in step.

```powershell
python -B tests/release_gate.py
dotnet tests/Runner.Tests/bin/Release/net10.0/Runner.Tests.dll --check-catalogue
dotnet build service/Echo.Online.csproj -c Release
node hosting/tests/districts.mjs Builds/Hosting17/wasm/wwwroot
python -B tests/release_gate.py --package Builds/Evolution35/Build35.zip
python -B tools/ios-store.py --xcode Builds/Release100/Heist35B/EchoHeist/iOS/Xcode
```

The package gate requires a clean committed hosting tree. Set `ECHO_DASHBOARD_QA=1` for the dashboard browser paths. Generate the catalogue after reviewed content edits with `--catalogue`. Keep release proof fixtures under review. The expansion exercise uses only temporary compiled test content.

## Before release

1. Have fresh players and returning players try 35, 40 and 44 on phones. Check whether they can explain the next action and distinguish a local owl from Nightwing. The proposed target is eight out of ten players without coaching. Check the legibility of the action prompts, the gallery entrance and the final seal warning.
2. Profile on physical low-end Android and iPhone hardware. Check frame pacing, thermals, battery, memory, touch latency, safe areas, audio interruptions, vibration, suspension, best playback and recoveries. Browser automation cannot resolve these questions.
3. Compile and sign on an approved Mac, check native upgrades with copies of prior saves and test signed builds against a compatible private server. Native candidates use the configured hosted API, which still serves the previous release until deployment is approved. Avoid testing this candidate with a valued production profile.
4. Validate real provider credentials and live infrastructure only under release approval. Keep the player, server and verifier together. Preserve the prior release package and database backup. No production rollout was performed.
