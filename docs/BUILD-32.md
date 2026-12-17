# Echo Heist 1.0.0 · Build 32 · Ember Works

Open Vaults, choose Practice and select Ember Works. Choose any vault from 21 to 30. Guide demonstrates a clean route and Take Control hands the run to the player.

## Playing the district

The runner now enters a blast door on foot. The shutter covers the camera cut to the next deck. Follow the crystals to see which way to run after a change of direction. Each chamber needs its three crystals and its machine objective. The turquoise gate lights indicate progress.

| Vault | New challenge | What to do | Normal guide time | Points |
| --- | --- | --- | ---: | ---: |
| 21 · First Shift | Coolant drone | Tap Echo beside the blue drone. Cross on blue, then jump the broken line. | 7.00 s | 4,895 |
| 22 · Copper Run | Low baffle | Jump the missing belt and hold Down at the striped hood to slide. | 6.87 s | 4,897 |
| 23 · Smelter Row | Pressure valve | Hold Down until the wheel fills. Cross the stopped press. | 10.50 s | 5,593 |
| 24 · Counterweight | Ladder and catwalk | Hold Up at the yellow rungs. Pause on the ladder or jump off. Reach the top to lock the landing. | 11.65 s | 5,476 |
| 25 · Casting Line | Fuse carrier | Stun the red sentry with Dash or lure it into an Echo to power the gate. | 13.67 s | 6,396 |
| 26 · Furnace Choir | Echo hoist and hammer | Cross the violet pad, board the lift and cast Echo. Time the hammer before operating the wheel. | 16.03 s | 6,035 |
| 27 · Magnet Yard | Magnetic drag | Climb against the changing pull and dash through the coil. | 20.30 s | 6,546 |
| 28 · Blacksteel Bend | Charging ram | Watch the warning line. Intercept the ram with a dash to recover the fuse. | 20.90 s | 6,362 |
| 29 · The Crucible | Timed sliding gate | Wait in front of the hood for a clear window. Slide and evade the hopping sentry. | 24.42 s | 7,209 |
| 30 · Heart of Brass | Seven chambers | Combine cooling and guard stuns. At the last turbine climb, prime the valve and activate the drone. | 29.73 s | 7,639 |

Times are from recorded inputs and are not estimates for a new player. The campaign par times and credit formulas stay unchanged.

The coolant meter shows the remaining safe crossing window. An amber signal and vent sound warn before the jets return. Jump the hot jets or use Echo again near the outlet. Machine progress resets on a hit. Collected crystals remain collected and a second stun of the same guard in a chamber cannot award a second bounty.

## Integration and compatibility

- Foundry.cs runs at 60 simulation ticks per second. It is compiled into Unity, the test harness, the local service and the hosted replay verifier. FoundryArt.cs draws the machinery from that state. The shader lights, bursts and audio cues have no effect on contacts.
- The existing 41 chambers keep their authored plans, directions, checkpoints, cache slots and crystal positions. No new gestures are required. User-created patrol and press settings remain authoritative. The campaign finale sequence applies only to the stock level.
- Rules 10 select the new simulation. Earlier local replays and suspended runs use their original movement. Fresh competitive submissions require the matching rules version. Ship the player and verifier together. No database schema changes are needed.
- Arena keeps both runners in view on the same deck. In different chambers, an ahead or behind indicator replaces extreme zoom. No change to winner selection.
- Build 32 is a development candidate. The production deployment and native installations are separate.

## Verification

- The .NET release gate passed. It checked 632 pickups across 50 levels, all 120 district guides across three difficulties, saved-run continuation, the original first ten input hashes, all 50 rule 8 replays and ten prior Ember Works rule 9 replays. The 196,800-frame district stress loop allocated zero managed bytes during simulation.
- FoundryTests checked 31 grounded transfers, seven slides, 38 ladder contacts, four ram charges and 27 cooling activations on Normal. Extra checks cover expiry, reactivation, an overheated floor, a partial valve turn, jump assist, stopping on a rung, a safe waiting spot, missed crystals, a coil bypass attempt and duplicate guard rewards.
- Unity WebGL passed the foundry browser exercise on WebKit and Chrome at phone dimensions. It walked into the first locked gate, tapped Echo, confirmed the grounded arrival, then replayed all ten guides with the expected scores on each engine. A separate Chrome touch test covered simultaneous movement and Echo across all five districts.
- The published WebAssembly verifier checked all 50 scores and 40 custom layouts, including invalid and incomplete races. The isolated Linux package test verified the upgrade, score submission, rankings, cloud save, replay compatibility and Arena. Physical touch latency, sustained frame rate, haptic intensity and audio balance still need device review.

## Reproduce

Run from the repository root after exporting WebGL and refreshing the two matching release packs. Use an isolated development server for the browser exercises.

```text
python tests/release_gate.py
node hosting/build-host.mjs
node hosting/tests/districts.mjs hosting/runtime/wwwroot
python tests/runner_web.py <standalone-web-player-url> chrome --foundry
python tests/runner_web.py <standalone-web-player-url> webkit --foundry
python tests/runner_web.py <standalone-web-player-url> chrome --district-input
```
