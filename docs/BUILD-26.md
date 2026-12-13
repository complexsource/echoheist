# Echo Heist 1.0.0 · Build 26

Branch `codex/build-26`. The branch targets a test release. Merging to main triggers the existing production pipeline. Do not use the test country list as a launch approval.

## Playing and operating the new features

- Open Vaults to preview the selected level. Pause a campaign and open Map to inspect the 3D playfield, move up or down and change zoom. Hint uses the recorded route near the player. The demo never advances a live run. Reduced effects keeps the miniature still.
- Open Achievements for badge progress, credit values and pinning. An earned badge pays 15 local credits once. The verified event wallet is separate.
- In Content Studio create a practice course for Build 26 or later. Set a district, start, escape, two to five decks, surface types, crystals, hazards, guards and connecting ladders. Tune Dash and Echo cooldowns within the allowed limits. Verify the solution before publishing. A stored replay must pass the same simulation on the server. Check the preview, translations, UTC window, build and platform before publishing.
- Courses use their own geometry with the Neon Junction rules. They are available through Field Inbox and pinned competition layouts. The original ten campaign records and personal ghosts remain separate. Earlier players never receive the new layout format. New models, skeletons, physics rules and executable code still require an app release.
- Content can feature a timed appearance using built-in gear and victory styles. It does not change what a player owns. The client uses device language for core French and Spanish navigation labels. Other strings fall back to English. Scheduled content has its own locale selection and fallback.
- In Service health, view the last hour of API timings, currently open race rooms and 24 hours of optional game error and interruption counts. These counts exclude raw stack traces and exception text. Interrupted sessions include abrupt exits and lost power. They are not confirmed OS crashes.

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
