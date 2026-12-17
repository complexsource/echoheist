# Echo Heist 1.0.0 · Build 36

Release notes for 18 December 2026. This release brings the [Build 35 campaign](BUILD-35.md) and the changes below into the same player, verifier and service. The last production baseline was Build 34. The [150 recorded routes](BUILD-35-ROUTES.csv) still match. The route report describes successful control inputs and is independent of player discovery time.

## Play

- Take a detour in any vault. At a secret entrance, hold Down and back before taking the first pickup. Once you have the relic, aim for the second ring before it fades. It pays 150 bonus points once. Missing it never blocks the exit.
- Each of the five guardians has three seals. A well-timed defence near the marked strike pays 80 points once per seal. Dash in Neon Heights, change depth in Tideglass, jump or cool the blast in Ember, jump in Sky Gardens or use the double in Starfall. A successful defence cancels the follow-up. Easy skips the follow-up. Normal and Expert warn before another strike if the player lingers.
- Authored objectives now have terrain profiles, moving district landmarks and animated attack and retreat cues. Five unlockable outfits add attached geometry that follows the rig. The introduction and finale cards can be skipped. Each district has its own score, with music ducking for action effects and passage sounds on web and native.
- The season 7 migration archives local season 6 records once. Prior progress and cosmetics remain. Historical times and scores stay out of current competitive rankings. Keep rules, UI and server releases together.

## Create a course

In Content Studio choose practice, choose a vault from 11 to 50, then Customize this layout. Add challenge passages to select a local objective, threat and pickup per crossing. Reorder up to seven crossings. Verify the route and preview the winning replay. Changing a crossing invalidates the preview. A failed route must be revised or supplied with a successful input tape. A published revision is separate from the campaign. Pin the verified revision for a tournament.

The optional arrays `acts`, `risks` and `tools` extend format 2. Each has one entry per plan character. Objective codes use 100 times the source vault ID plus its one-based passage index. Only same-district objectives are allowed. Threats use 0–5, powers 1–9. New courses require minimum build 36. Older drafts without these arrays keep the original behaviour. The server and shared C# simulation validate the plan. No database migration is needed for these fields. New art, new verbs and new districts still require a player release.

## Verification and release

- Run `python -B tests/release_gate.py` for gameplay and route integrity, then the repository qualification workflow for deployable source, compatibility, migration, admin, replay, recovery and capacity checks.
- Build 36 cleared 150 difficulty routes, 186 passage checkpoint comparisons, 50 secret detours, 15 guardian seals and the previous 50 campaign recordings. Secondary ring payout and defence checks include focused boundary tests. Clean C# builds and deterministic test results do not measure human difficulty.
- The local deployment package passed the disposable Linux database and dashboard checks, including custom course publication, older client exclusion, MFA and restore verification across 61 tables. Browser checks covered 35, 40, 44, manual input takeover, the violet ability and WebKit garden sounds.
- For the production check compare both origin fingerprints against the release pack. Check the game, registration status, private API denial and dashboard sign-in without creating live profiles. Keep production data and existing secrets. If rollback is required use a coordinated compatible player, service and verifier. Never overwrite live saves with a test database.
- Android debug signing and the unsigned iOS device archive are intended for testing. Distribution signing, manual upgrade checks, input quality, actual phone audio and haptics, device performance and player testing remain separate gates.
