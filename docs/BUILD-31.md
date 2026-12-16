# Echo Heist 1.0.0 · Build 31

This candidate covers the 50 authored campaign vaults. Open **Vaults → Practice** to try a specific crossing without changing campaign progress. The game still uses the existing 13+ onboarding and account policies.

## Finding the violet locks

Echo is available from the start. Follow the gold crystal markers and the violet ring. At a wall the arrow points toward the right depth. When the Echo symbol lights up, tap the ring or the violet action button. On a keyboard press E. If Echo is recharging, stay near the ring. On a two-ring route, unlock the nearer one first.

- **12 · Pearl Arcade** — Start left. Rise over the coral, then dive to the low ring. The second crossing goes right.
- **13 · Blue Grotto** — Start right. Swim underneath the hanging coral, rise to the high ring and activate Echo. A crystal already collected from the ring does not by itself open the wall.

## Changes for players

- The game checks the path of the suit between simulation steps against a crystal, including the moving lift. Touching the edge counts. Passing far above it does not. A crystal touched on the same step as damage is awarded once before the hit penalty.
- Neon Heights keeps long optional cable rides in 3–7 and 9. Hold Up and tap Dash at the cable. Jump to leave early. Short redundant cables are gone. Ladders remain available. Sliding has a lowered pose, a trail and a sound on entry.
- In Tideglass Bay, the wall and the usable end of the sonar range coincide. Either control sends the same input. One pulse collects the pearl in its socket once. Camera framing favours the approaching lock and respects reduced motion.
- Ember Works, Sky Gardens and Starfall Keep guard one-way crossings against missed crystals. Belt animation uses speed relative to the belt. The last Sky Gardens crystal sits on the landing arc. Grabbing the vine and jumping away are separate actions. Recovery restores a usable vine. Platforms that require a vine allow a full swing.
- Pickup tones rise with the chain. Nearby patrols and hazard warnings have directional sound. Jumping past a patrol uses a rounded upper edge. Airborne ladder catches are more forgiving on descent.

## Validation

The tables below use the actual Normal guide playback. Score and time are reference values for that route. Elapsed seconds are simulation time. The ladder count includes optional routes. All 50 levels also cleared on Easy, Normal and Expert in the simulation suite.

- The suite checked 632 crystal awards, platform support for collectibles, ladders, switches, hazards and patrol spawns, 50 underwater lock positions, 164 chamber recoveries, 20 vine resets and six slide sections. All 250 campaign objectives and 550 daily combinations passed.
- All 50 previous rule 8 guides reproduced their original scores. The new WebAssembly server verifier matched all 50 current routes. It also checked 40 custom routes, partial submissions and Arena results. The packaged server passed an isolated Linux database upgrade, save, replay and multiplayer checks.
- The 180,000 randomized ticks and 196,800 seeded chamber stress steps allocated no managed memory inside the measured simulation loops. Rendering, audio and native drivers are outside that measurement.
- Chrome and WebKit at 844 × 390 both passed direct ring taps in levels 12 and 13. Chrome also passed the Echo button at the closed wall, all ten Tideglass guides and touch input in all five districts. In WebKit the initial tour timed out advancing from 48. A focused repeat of 41–50 passed the transition, finale and guide takeover. All 50 browser scores matched the simulation across those runs.
- Android ARM64 passed APK integrity and v2 debug-signature verification. Unity exported the iOS Xcode project with build number 31. The archive integrity check passed. No iPhone binary was signed. Device performance, subjective difficulty, haptics and real-device audio remain unmeasured.

## Release notes

Deploy the player and verifier together. Scoring and physics changed, so both use rules 9. Old local guides and saved runs keep their prior rules and cannot post a new ranked result under those rules. Existing profiles require no reset. The website must be running the matching verifier before testing new online scores.

Run the simulation and reference input checks with `python tests/release_gate.py`. After exporting Unity and rebuilding the hosting packs, use `node hosting/tests/districts.mjs hosting/runtime/wwwroot`. Serve the packaged web player locally and run `python tests/runner_web.py URL webkit --sonar` for the two specific locks, `chrome --tideglass` for swimming and `webkit --tour` for the campaign. Append `--final-district` to the tour command for the last ten.

## Neon Heights

| # | Vault | Crystals | Ladders | Points | Seconds |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | Skyline Relay | 8 | 6 | 4524 | 13.45 |
| 2 | Neon Junction | 10 | 16 | 4376 | 24.95 |
| 3 | Central Station | 12 | 17 | 5750 | 29.33 |
| 4 | Molten Vault | 12 | 12 | 5122 | 47.47 |
| 5 | Frozen Circuit | 14 | 19 | 5521 | 32.03 |
| 6 | Gearworks | 14 | 21 | 5916 | 31.20 |
| 7 | Shadow District | 16 | 23 | 7055 | 33.50 |
| 8 | Reactor Depths | 16 | 22 | 6977 | 37.33 |
| 9 | Sky Fortress | 18 | 26 | 7033 | 45.73 |
| 10 | Chrono Core | 20 | 30 | 8255 | 45.58 |

## Tideglass Bay

| # | Vault | Crystals | Crossings | Points | Seconds |
| ---: | --- | ---: | ---: | ---: | ---: |
| 11 | First Dive | 6 | 2 | 4743 | 10.52 |
| 12 | Pearl Arcade | 6 | 2 | 5594 | 10.40 |
| 13 | Blue Grotto | 9 | 3 | 5336 | 15.98 |
| 14 | Bell Tower | 9 | 3 | 5170 | 17.07 |
| 15 | Sunken Tram | 12 | 4 | 5933 | 21.18 |
| 16 | Whale Passage | 12 | 4 | 5961 | 20.97 |
| 17 | Coral Crown | 15 | 5 | 6863 | 25.83 |
| 18 | Undertow | 15 | 5 | 6568 | 28.82 |
| 19 | Mirror Reef | 18 | 6 | 7346 | 33.62 |
| 20 | Leviathan Lock | 21 | 7 | 8288 | 38.13 |

## Ember Works

| # | Vault | Crystals | Crossings | Points | Seconds |
| ---: | --- | ---: | ---: | ---: | ---: |
| 21 | First Shift | 6 | 2 | 4888 | 7.50 |
| 22 | Copper Run | 6 | 2 | 4888 | 7.50 |
| 23 | Smelter Row | 9 | 3 | 5584 | 11.07 |
| 24 | Counterweight | 9 | 3 | 5452 | 13.23 |
| 25 | Casting Line | 12 | 4 | 6379 | 14.77 |
| 26 | Furnace Choir | 12 | 4 | 6012 | 17.55 |
| 27 | Magnet Yard | 15 | 5 | 6489 | 24.12 |
| 28 | Blacksteel Bend | 15 | 5 | 6198 | 25.20 |
| 29 | The Crucible | 18 | 6 | 7054 | 28.13 |
| 30 | Heart of Brass | 21 | 7 | 7278 | 35.97 |

## Sky Gardens

| # | Vault | Crystals | Crossings | Points | Seconds |
| ---: | --- | ---: | ---: | ---: | ---: |
| 31 | Seedling Steps | 6 | 2 | 4880 | 8.05 |
| 32 | Kite House | 6 | 2 | 4880 | 8.05 |
| 33 | Tea Lanterns | 9 | 3 | 5560 | 12.73 |
| 34 | Lotus Crossing | 9 | 3 | 5563 | 12.50 |
| 35 | Silk Canopy | 12 | 4 | 6387 | 17.55 |
| 36 | Hanging Market | 12 | 4 | 6248 | 16.85 |
| 37 | Wind Chimes | 15 | 5 | 7016 | 24.00 |
| 38 | Glass Orchard | 15 | 5 | 6942 | 23.88 |
| 39 | Rookery | 18 | 6 | 7909 | 29.42 |
| 40 | Temple of Wind | 21 | 7 | 9031 | 31.28 |

## Starfall Keep

| # | Vault | Crystals | Crossings | Points | Seconds |
| ---: | --- | ---: | ---: | ---: | ---: |
| 41 | Blue Hour | 6 | 2 | 4876 | 8.27 |
| 42 | Moon Dial | 6 | 2 | 4876 | 8.27 |
| 43 | Orbit Rail | 9 | 3 | 5567 | 12.27 |
| 44 | Mirror Clock | 9 | 3 | 5557 | 12.90 |
| 45 | North Star | 12 | 4 | 6242 | 17.22 |
| 46 | Eventide | 12 | 4 | 6233 | 17.87 |
| 47 | Twin Eclipse | 15 | 5 | 6932 | 21.23 |
| 48 | Broken Minute | 15 | 5 | 6923 | 21.85 |
| 49 | Nightfall Spire | 18 | 6 | 7603 | 26.48 |
| 50 | The Last Sunrise | 21 | 7 | 8288 | 30.82 |
