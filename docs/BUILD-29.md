# Echo Heist 1.0.0 · Build 29

This branch expands the Unity campaign to 50 vaults. Choose **Vaults → Practice** and tap a district to play its first vault immediately. Select a card for a live preview, the complete route map, or a three-star guide. **Take Control** leaves the guide in unranked practice. Campaign unlocks still require a clear.

## How to play

| Vaults | District | New route choices | Finale |
| --- | --- | --- | --- |
| 01–10 | Neon Heights | Use a decoy on a scanner deck. Hold Down and tap Echo at a neon shelter to hide. At the rooftop cable hold Up and tap Dash. Evade tracking hounds and climb past the Warden. | Chrono Core |
| 11–20 | Tideglass Bay | Swim in both axes, read the reef openings and cast Echo at violet bells. Distract a manta and time dashes through jellyfish pulses. | Leviathan Lock |
| 21–30 | Ember Works | Jump broken belts. Cross violet before casting Echo on the lift so your double powers it. Pull Down by a valve to cool the exit. Watch for presses, magnetic drag and beetles. | Heart of Brass |
| 31–40 | Sky Gardens | Run over a flower and hold Jump to glide. Cast Echo on the middle island, hold Up near the vine, then jump from the far swing. Watch the owls, thorns, gusts and folding petals. | Temple of Wind |
| 41–50 | Starfall Keep | Rebuild broken spans with Echo. Use Up at the moon rune to run on the ceiling and Down at the sun to return. Stay ahead of a delayed reflection and dodge the pendulum. | The Last Sunrise |

Each district introduces its controls before combining them. The original ten routes and alternate exits remain. The 40 new vaults use 164 crossings in total, with two to seven per vault. A crossing uses one of ten layouts in its district. Each vault has an authored sequence, direction changes, time target, contract and cache. Mechanics and enemies recur within a district. The challenge is how to combine them. Three lights above each gate indicate the crystals collected on that crossing. The next crossing provides a checkpoint.

## Technical notes

- `game/Assets/Runner/Districts.cs` contains the new routes and 60 Hz simulation shared by the player and replay verifier. `DistrictArt.cs` and `RunnerMesh.cs` build the 3D objects. A four-panel illustrated atlas supplies the new backdrops. The side-view camera, rig, moving parts and visual effects are rendered in Unity.
- A vault slot is zero-based within a ten-vault district. `HeistProfile.Slot` reserves 30 score and time slots per district, ten per difficulty. The first 30 keep their old positions. Migration accepts old ten-vault saves, including abbreviated saves with untouched arrays omitted. Existing Neon Heights cosmetics remain earned. All 50 vaults grant a combined 150 stars, 50 caches and 50 contracts.
- Progress masks use signed 64-bit fields with 50 active bits. They fit exactly in JSON numbers. No SQL schema change or live reset is needed. Test the upgrade with a separate profile. Older apps cannot read the expanded save format. Avoid alternating Build 28 and Build 29 on one cloud profile.
- The server accepts vault numbers 1–50 for campaign records, races, ghost verification, tournaments and operations. Content for 11–50 requires at least Build 29. The existing geometry editor remains limited to the original platform layouts. New districts use authored mechanics. Daily and weekly selections retain their original ten-vault schedules for cross-version consistency.
- Replay rules still identify as version 7. All original guide and alternate-exit receipts are regression-tested. Arbitrary older inputs that coincide with new two-button shortcuts could replay differently. Keep multiplayer tests on matching builds and gate new tournaments to current clients during rollout.

## Repeatable checks

1. In PowerShell at the repository root, set `$env:ECHO_TEST_TAPES="$pwd/Builds/B29"` and create that directory. Run `dotnet run --project tests/Runner.Tests -c Release`. Tests read checked-in controller recordings. The optional argument `-- --record-districts` regenerates only the 40 new guides when deliberately changing the rules. Review changes to recorded scores separately.
2. Use `./tools/export-candidate.ps1 -Candidate Vaults29 -BuildNumber 29` with a fresh candidate name. It exports WebGL, Android and iOS in series. The iOS export requires Xcode on macOS to compile and sign.
3. Serve the exported EchoWeb directory on loopback for browser checks. Run `python tests/runner_web.py http://127.0.0.1:8000/ chrome --district-input`. Also run `--districts`, `--vault-network` and `--tour`. The tour supports both chrome and webkit.
4. After an intentional release build, use `python hosting/package.py --web Builds/Release100/Vaults29/EchoWeb --output Builds/B29/EchoHeist-Hostinger.zip --sync` to regenerate both deployment archives. Run `node hosting/tests/districts.mjs` and `node hosting/build-host.mjs`.
5. Run `python hosting/tests/linux.py --package Builds/B29/EchoHeist-Hostinger.zip --upgrade-db --districts` in Docker. To test the committed deployment, use `--repo` instead of the package argument and enable `ECHO_DASHBOARD_QA=1`. This uses disposable databases and local test accounts.

## Validation on 16 December 2026

- All 150 vault and difficulty pairs cleared with three stars. New routes also passed mid-run state reconstruction, receipt equality, checkpoint checks and repeat reward checks. The simulation stress tests covered 196,800 new and 180,000 legacy ticks, measuring zero managed allocations within the tested loops.
- The compiled WebAssembly verifier reproduced all 50 scores and Arena finishes, rejected truncated finishes and rejected extra frames. The database accepted all 50 scores, four new finale leaderboard queries and a complete 50-bit cloud save. A stale update was rejected. Content Studio published and withdrew a vault 50 mission while hiding it from Build 28.
- The committed deployment and the packaged server passed isolated Linux and MariaDB checks. Coverage included authentication fixtures, social restrictions, database upgrade and recovery, dashboard, rewards, competition and the existing Arena lifecycle.
- Chrome and WebKit each completed all 50 guides with the expected scores. WebKit repeated the full tour on the final export. The final player passed Chrome joystick and simultaneous Echo checks in all five districts, layout checks at five landscape sizes from 667 × 375 to 1366 × 768, and WebKit navigation and map checks.
- The ARM64 Android APK is debug signed and passed signature verification. The Xcode archive contains the Unity project and Build 29 metadata. These checks do not cover physical phones, signed iOS execution, sustained frame rates, heat, battery consumption or human difficulty tuning. No production rollout is part of this branch.
