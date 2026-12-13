# Echo Heist 1.0.0 · Build 26

Branch `codex/build-26`. The branch targets a test release. Merging to main triggers the existing production pipeline. Do not use the test country list as a launch approval.

## Playing and operating the new features

- Open Vaults to preview the selected level. Pause a campaign and open Map to inspect the 3D playfield, move up or down and change zoom. Hint uses the recorded route near the player. The demo never advances a live run. Reduced effects keeps the miniature still.
- Open Achievements for badge progress, credit values and pinning. An earned badge pays 15 local credits once. The verified event wallet is separate.
- In Content Studio create a practice course for Build 26 or later. Set a district, start, escape, two to five decks, surface types, crystals, hazards, guards and connecting ladders. Tune Dash and Echo cooldowns within the allowed limits. Verify the solution before publishing. A stored replay must pass the same simulation on the server. Check the preview, translations, UTC window, build and platform before publishing.
- Courses use their own geometry with the Neon Junction rules. They are available through Field Inbox and pinned competition layouts. The original ten campaign records and personal ghosts remain separate. Earlier players never receive the new layout format. New models, skeletons, physics rules and executable code still require an app release.
- Content can feature a timed appearance using built-in gear and victory styles. It does not change what a player owns. The client uses device language for core French and Spanish navigation labels. Other strings fall back to English. Scheduled content has its own locale selection and fallback.
- In Service health, view the last hour of API timings, currently open race rooms and 24 hours of optional game error and interruption counts. These counts exclude raw stack traces and exception text. Interrupted sessions include abrupt exits and lost power. They are not confirmed OS crashes.

## Closed playtest

Keep public competition disabled and leave `ECHO_ELIGIBILITY_RELEASE` unset. This mode requires active registration, Google private saves and an MFA security operator. It has no test passwords, automatic enrollment or special usernames. Do not set `ECHO_ISOLATED_TEST` or switch on public launch flags.

1. In Players, check the exact registered username and player ID. Select **Enable online test** and confirm. This grants 14 days for that ID. A registered guest must link Google to the same profile to use it. A saved age of 18 or higher is required. This is a self-declaration.
2. In Build 26, sign in with Google, open Crew and select Ranks or Friends. Choose your country of residence (India, United States, United Kingdom, Canada or Australia), review the terms and confirm. The session must have its own valid admission. The player controls rankings and friend sharing independently in Privacy. For head-to-head races both players must accept the friendship and enable sharing.
3. For events, use Field Inbox and Events. A live tournament requires a published schedule and a compatible client. The public rollout status stays closed. Invitations confer no admin permissions, wallet balance or automatic participation.
4. In Players, select **Revoke online test** to end access on all devices while keeping progress. Suspension also removes the invitation. Check Activity log for changes. Expiration is enforced on reads independently of cleanup. Public eligibility configuration disables this mode. Before any wider rollout review test scores, events and awards separately.
5. The additive `online_testers` table references players by ID with cascading deletion. Security staff use the existing versioned `POST /admin/data/player-change` API with action `enroll` or `revoke`, reason `Closed playtest`, matching id and confirmId, current revision and the displayed username on enrollment. No grants ship in source.

## Regional rollout

Private backup is independent from competition. Self-declaration records the player’s own answer. It establishes neither identity nor parental approval. Keep the deployment allowlists empty until a publisher review covers the proposed feature and territory. Do not enter credentials into the repository, workflow logs or dashboard notes.

1. Use the existing Google private-save and registration settings, encrypted profile storage and an MFA-protected security operator. Maintain the same profile encryption key across deployments.
2. On an approved deployment only, select `ECHO_ELIGIBILITY_RELEASE=profile-v1`. Set `ECHO_PROFILE_MARKETS` to a JSON object mapping reviewed two-letter country codes to integer minimum ages from 13 to 21. Missing or malformed maps grant no competition access. Additional codes must also be present in `ECHO_EXTRA_MARKETS`.
3. Define `ECHO_SOCIAL_MARKETS` and `ECHO_EVENT_MARKETS` as separate comma-separated subsets. In Launch policy enable only the countries and activities that have been cleared. The strictest of the deployment minimum, global policy and regional minimum wins. Policy edits invalidate existing grants. To pause competition, disable the relevant policy and check the effective state.
4. A Google-linked player chooses a region in Crew. The server checks their existing registered age and current session. The profile remains private until the player opts into sharing or rankings. Check that private saves still work when access expires or a country is withdrawn.
5. Validate a real Google callback, an eligible and an ineligible account, guest upgrade, sign-out and erasure on both device families before broad release. The automated suite uses synthetic identities.

## Friend races

Two eligible players add each other, accept the friendship, enable friend sharing and choose the same vault under Crew → Friends → Live. Both friend and event access are required. An invitation stays open for 45 seconds. The second player starts a six-second countdown. Each client plays locally with three lives, no jump assist and no personal ghost. The race clock continues while paused.

Each client sends its current crystal count about once a second. This display is informational. There is no remote avatar simulation, chat or public matchmaking. Finish requires a valid replay and enough elapsed server time. The first valid server receipt fixes each time, including connection delay. Results are for private play only. No leaderboard points, coin payouts or campaign changes are granted. Lost connectivity can end the race. The player can finish in practice.

The additive `friend_duels` table stores one short-lived room per sorted player pair. It holds a random room ID, rules version, level, host, timing and progress counts. Replays are checked in memory. Rooms expire after five minutes of racing or shortly after both players finish. A block, friendship removal or withdrawal clears the room. Both player references cascade on deletion. Existing expiry maintenance clears old rows. Back up the database before deploying. Application rollback can leave this unused table in place.

## Validation

Use `tests/Runner.Tests` with `ECHO_TEST_TAPES` set to a disposable directory. Build the Unity platforms using `tools/export-candidate.ps1` with a fresh candidate directory and build number 26. Package the web export with `hosting/package.py --sync`. Check that the regenerated deployment and Git packs match using `tests/candidate.py`.

Run `hosting/tests/linux.py --repo --upgrade-db` on a disposable host with dashboard QA enabled. It creates temporary MariaDB and Node containers, tests a schema upgrade and restore and verifies Google-only region gates, profile privacy, independent layouts and friend races. Separate runs use `--google-player`, `--ops-player`, `--player-only` and `--contention-only`. Concurrent jobs must reserve two adjacent ports each. Never point these fixtures at live player data.

## Candidate evidence

The final Unity 6000.3.18f1 player source is at `a42f785`. The packaged web player and verification runtime are at `e6085d3`. The same build number, application ID and semantic version are used on Android and iOS. Deployment, store signing and public campaign activation were not performed.

| Area | Evidence | Limits |
| --- | --- | --- |
| Rules and campaign | All ten main routes and ten alternate exits. C# and WebAssembly agree on points and timing. The deterministic stress test ran 180,000 ticks without managed allocations inside its measured loops. | This measurement covers the simulation. It excludes graphics, sound and network activity. |
| Deployment | [GitHub operations workflow](https://github.com/complexsource/echoheist/actions/runs/49145546432) and the isolated packaged service passed. Local qualification logged 34 PASS lines, including schema migration and backup restoration. | Temporary Node and MariaDB containers with synthetic players. No production changes. |
| Dashboard | Chrome and WebKit covered role restrictions, MFA, audit, report filters, moderation, course authoring, responsive navigation, rewards, tournaments and service health. | No live player information used. |
| Play and controls | Chrome and WebKit passed the map, previews, career, published custom course, Echo drill, two-thumb ladder input, settings, audio and checkpoint recovery. Both passed eight landscape layouts. Chrome first timed out while waiting for an airborne frame after resume at 960 × 432. Two isolated repeats passed all eight without a code change. | Browser layouts emulate cutouts and dimensions. Recheck the resume-to-jump gesture on a phone. |
| Accounts and online | The simulated Google flow in both browsers retained guest ID and earned rewards across linking and restore. The two-session API tests checked mutual friendship, timers, replay verification, blocked access, invalid results and policy changes. Each browser played one side against a scripted peer and showed the rival’s updated count. | A real Google account and two independent physical devices were not used. |
| Performance | A short local Chrome run at 1688 × 780 on Intel graphics measured a 16.7 ms median frame interval and 17.2 ms p95. Battery mode measured 33.3 ms median and 34.0 ms p95. | No phone thermal, power or sustained frame-rate claim. |
| Service concurrency | Eight clients completed 128 reads on loopback with a 21.1 ms median and 49.7 ms p95. Concurrent save, consent, linking, check-in and block pagination checks passed. | This isolated sample does not predict live capacity. |
| Native journeys | [Android emulator and iPhone Simulator](https://github.com/complexsource/echoheist/actions/runs/49145162105) both passed first launch, age entry, guest choice, remembered profile, inbox, settings, vault map, sound controls and campaign entry. The evidence archives contain 16 Android and 20 iOS screen captures. | The workflow isolates production hosts. These are simulated devices. |
| Android | APK and test AAB passed package ID, build code, architecture, signature and adaptive icon checks. | Debug certificates only. Use a release key for distribution. |
| iOS | [Hosted Mac device build](https://github.com/complexsource/echoheist/actions/runs/49145838793) produced the unsigned ARM64 archive after the original Mac job was cancelled in the queue. The IPA passed bundle identity, platform, icon and executable checks. | Requires signing before installation. No App Store or TestFlight upload. |

### Internal handoff

The local candidate is in `Builds/Release100/Final26`. Use this directory for the final player and server pair. Earlier local candidate folders include superseded builds with the same marketing version. The packaged app uses the configured public service when installed. Branch-only features require a matching service deployment. Testing this build does not promote the server.

| Relative file | SHA-256 |
| --- | --- |
| `EchoHeist/Android/EchoHeist.apk` | `31347b8232d5f6f883927aea59bbe2c8fbc7e04a0ffef7ccd3feb25e14cf21de` |
| `EchoHeist/AndroidBundle/EchoHeist-test.aab` | `896275a754057f0dc12439b8125484f34fce8da15f079246d0ffaba6b1e14454` |
| `EchoHeist/iOS/EchoHeist-1.0.0-build26-unsigned.ipa` | `b636d93b98028fbbaae4bc0f862b8de0d3a71e50ffb1723ab0d26d9c8255e370` |
| `EchoHeist-Build26.zip` | `f13800b5d31c9eef0a8eaea2801a74dd912aecbede0cb873ed965e6f06a802a4` |

### Before a public rollout

1. Review territory and age settings, data collection and moderation readiness with the publisher. Exercise the privacy, account deletion and region controls with the intended operator roles.
2. Test a real Google sign-in, linking conflict and restore using approved credentials. Verify access withdrawal and a complete two-phone race under normal and slow connections.
3. Validate iPhone and Android touch controls, recovery from backgrounding, device vibration, silent mode, thermal behavior and battery use. Complete human language review before describing the game as fully translated.
4. Production promotion requires an explicit release decision. Confirm the database backup and rollback path, then check both web and service fingerprints and the administrative login. Use platform signing credentials for store submissions.
