# Echo Heist · Build 34 · Sky Gardens

Local development branch `codex/build-34-sky-gardens` from Build 33 (`273f1e4`). Campaign vaults 31–40. No production data migration.

## Playing the district

Open Vault Network → Practice → Sky Gardens. Select a vault and press Play. Guide shows the route and Take Control hands it to you. A Practice run leaves campaign progress alone.

| Vault | What to try |
| --- | --- |
| 31 Seedling Steps | Run across the pink spring and hold Jump after takeoff. Release to descend. Press Down in free fall for a faster drop. |
| 32 Kite House | Hold Jump in the stream of petals to grow a leaf bridge. If you missed the stream you can charge it on the island. |
| 33 Tea Lanterns | Collect the centre crystal. Tap violet Echo to catch the vine. Tap Jump once to launch on the next gold arc. |
| 34 Lotus Crossing | Leave the fading lotus before it collapses. Tap Jump a second time in the air to extend your route. |
| 35 Silk Canopy | Board the green scarab. You can leap off early and use your Echo to distract the owl. |
| 36 Hanging Market | Hold Down on the lantern flower. The thorns close and the crossing opens. |
| 37 Wind Chimes | Climb the striped stem with Up. At the violet bloom, use Echo and then pull Up on the vine to ring the sun bell. |
| 38 Glass Orchard | The thorns alternate between open and folded. Dash through the bud to break it or time your passage. |
| 39 Rookery | The owl fixes a dive point. Move away from the brackets after it takes aim. On the vine, pull Down for the moon bell. |
| 40 Temple of Wind | In the first room, ring sun then moon. Reverse the sequence at the temple while avoiding Nightwing. |

## Simulation and compatibility

* The flight path, handoff, bell sequence, hazard clocks, dive targets and scarab motion are deterministic at 60 Hz. A violet cast can be buffered for 84 ticks on approach. The tether grows for 11 ticks and the first half swing lasts 65 ticks. Jump requests after attachment wait for both the bell sequence and the outward release region. Holding Jump from an earlier glide never issues a new jump.
* The fourth deck in selected vine chambers supports a scarab or a high branch. The deck is reconstructed from public tick state during resume. Health, scoring and collectible counts use the existing campaign systems. An exit crystal rises into a high landing arc in the current room only.
* `Gardens.cs` runs under rules 12 for the authored district only. `GardenArt.cs` uses procedural meshes, the existing material pool, live wrist transforms, directional cues and reduced-effects settings. Pose channels are part of the recorded double. Audio cues layer the existing sound bank with separate pitch, delay and haptic events.
* Custom courses continue using their published crossing behavior. The previous Normal tapes are retained in `tests/Runner.Tests/gardens-v11.txt`. The Unity game and the server verifier must ship together. Existing clients on rules 11 need the corresponding update for online features once rules 12 goes live.
* To regenerate just these guides use `dotnet run --project tests/Runner.Tests -c Release -- --record-gardens` from the repository root. Review the 10 tapes and the reference scores before accepting them. Recordings are made with controller inputs only.

## Checks

The local simulation passed all 150 campaign difficulty routes, all 250 objectives, 550 daily combinations and 50 weekly schedules. All 30 Sky Gardens routes had zero hits, three stars and completed contracts. See [the route report](BUILD-34-ROUTES.csv) for the per-vault results. Difficulty 0 is Easy, 1 is Normal and 2 is Expert.

Garden checks cover the 41 crossings, 20 full and partial stick approaches, 31 suspended runs restored mid-action, old and new replays, a buffered cast on landing, a near-ready cooldown, early and queued jumps, bell order, mirrored grips, the updraft ceiling, dash and thorn contact, prolonged hangs, jumping off a stem, the double leap, retreat to the dock, dive targeting, and tap and hold at the exit crystal.

Use `tests/runner_web.py <local-url> chrome --bloom` for the manual Tea Lanterns input sequence and `--gardens` for the ten guide runs. These drive a real WebGL player. Browser emulation cannot validate phone haptics, speaker mix, sustained frame rate, battery use or the subjective feel of the controls on physical hardware.

## Package validation · 17 December 2026

The WebGL player was exported with Unity 6000.3.18f1. The test package SHA-256 is `15f1b71c851a50c5067d5d0ecdfa992639365ff49dc5d9dc2d318ccfaf2304a7`.

| Check | Observed result |
| --- | --- |
| Chrome and WebKit, 844 × 390, 2× pixel density | Each browser completed all ten Sky Gardens guides. Every vault number, receipt score and Practice life state matched. |
| Tea Lanterns | Direction and glide from keyboard, Echo and Jump by touch. Both engines reached the first transfer with all three crystals. Chrome also passed the local QR preview path. |
| Chrome Web Audio | `--bloom --garden-audio` observed non-silent sound buffers starting for the spring, Bloom cast and grip. |
| Standalone .NET online service | Built in Release with zero errors and warnings. |
| WASM rules | All 50 score receipts, Arena finishes, replay checks and 40 editable district plans passed. |
| Local Linux and database | `tests/release_gate.py --package` passed the isolated upgrade, all 50 scores, anti-replay checks, cloud save conflict protection, leaderboard, account, MFA, regional rules, Arena, tournament and 61-table restore tests. |

The first integration pass discovered a test that classified rules 12 as an unknown future protocol. The test now derives the unsupported versions from the package and checks missing, older and future versions. The same package passed the rerun. No live deployment, native binary signing or physical device session was part of these checks.
