# Echo Heist 1.0.0 · Build 27

## Race a friend

1. Use two different eligible, Google-linked profiles on the same Build 27 service. Enable friend sharing on both. Ranking visibility is a separate choice. A guest must link before racing.
2. Open Crew → Friends. Add the other player by ID and accept the invitation. Select the same numbered vault on both devices. Tap Live on each device within 45 seconds.
3. Wait for the shared countdown. The solid courier is yours and the mint projection is your friend. Each runner has their own crystals, guards, lives and Echo puzzles. Both play Normal with three lives and manual jumps. A practice or campaign best ghost never replaces a live rival.
4. Escape first to win. The service serializes finishes under both player locks, replays the inputs and commits the first valid finish. The other screen stops on its next successful update. Each player sees points, crystals, elapsed wall time, the decision and any event coins. A higher score can lose to an earlier escape.
5. Choose Rematch on both devices, or use Crew → Arena → Match history → Details → Race again. Both players must agree by entering the same vault. Arena also shows wins, losses, draws, win percentage and optional standings sorted by wins, then fewer losses, more draws and player ID.

The four-minute clock continues during pause. At the deadline the higher verified score wins, with equal scores recorded as a draw. Losing all lives ends the race. Leaving after the countdown forfeits. The remaining player can claim a disconnect result after 15 seconds without a heartbeat. A cancelled countdown or two abandoned connections have no award. If both devices disappear, the service expires the room without scheduling a background match.

Points freeze at the input prefixes received by the server. A rival can be a few frames behind on a slow connection. No client can set either final score. Racing does not change solo completion, ghost records or tournament scores.

## Administration

Use Multiplayer arena to search by exact username, player ID or room ID, narrow by vault, inspect both performances and browse completed races. The summary uses one match per pair. The player table shows personal records, the best score and coins. Live rooms show the latest 50 open invitations, countdowns and races across all vaults on refresh. Service health includes older friend races and Arena.

Support, moderation, analytics, publishing and security operators can read results. Only publishing and security can change the daily escape bonus. A change requires a reason and the current revision and writes the rewards audit trail. The default is five event coins for the first qualifying escape win per UTC day. The rival must have moved and be connected. Zero disables the award. Other wins never pay. Match history and the coin ledger commit in one transaction.

## Integration and storage

- POST `/api/duel/play` accepts a bearer session, rival ID, vault level, action (join, poll, finish or leave), room, local offset, peer cursor and base64 delta. Each frame is one little-endian uint32 from HeistRules.Pack at 60 Hz. Acknowledgements and cursors count frames. Identical retries are safe. Invalid controls, changed prefixes, oversized streams, premature finishes and stale rooms are rejected. Playback uses the normal Unity simulation with a small catch-up buffer. Requests have a separate rate budget so two players can share Wi-Fi.
- GET `/api/duel/history?offset=0` returns totals, a four-match page, standings, page flags and the current prize. Results are personal. Rankings require consent and current eligibility. Removed, hidden, suspended, blocked or ineligible accounts cannot expose a rival identity through history. The API never returns email, real name or age.
- GET `/admin/data/arena?q=&level=0&offset=0` returns a consistent read-only snapshot. POST `/admin/data/arena-prize` takes prize, reason and revision. All standard operator and request protections apply.
- `arena_rooms` stores only active inputs, capped at 14,400 frames or 57,600 bytes per runner. Matches delete the room on settlement. Expired rooms are excluded and purged by routine maintenance. `arena_matches` stores two mirrored records keyed by room and player without input streams. Account erasure removes that player's record and nulls the counterpart's rival ID. `arena_rules` stores the award revision. The existing coin ledger enforces one daily award per winner.
- Deploy the matching service, WebGL pack and verifier together. Build 26 clients retain the original /api/duel route and cannot race a Build 27 client. Earlier temporary races cannot be reconstructed. No production rollout, country expansion, entitlement changes, payments or external messaging are part of this branch.

## Reproducing the checks

Run the Runner.Tests project with a writable ECHO_TEST_TAPES directory. Use that path for `python -B hosting/tests/linux.py --repo --upgrade-db` with ECHO_DASHBOARD_QA=1. Use --arena-only for the isolated two-player regional suite. Use --player-only with ECHO_PLAYER_SCENARIOS=player-safety and ECHO_PLAYER_ENGINES="chrome webkit" for two independent Unity sessions and a verified escape. These tests use temporary MariaDB containers and synthetic players.

## Qualification · 14 December 2026

- The [Git deployment run](https://github.com/complexsource/echoheist/actions/runs/49168004410) passed on 759cb35. The isolated Linux package passed on a restored database and a second run checked a fresh database. The package identifies player `174b498d2506716bcadf` and server `7124ae59242ecea9a931`.
- Unity route tests covered all ten vaults, Echo mechanics, input buffers, saves, rewards and 180,000 randomized simulation ticks. The server replay tests matched the C# points and times. Online tests covered malformed and conflicting inputs, retries, simultaneous finishes, timeout points and ties, three-life elimination, leaving, lost peers, rematches, award limits, sharing, account deletion, MFA permissions and regional test restrictions.
- The Chrome and WebKit journeys used two Unity instances with separate local profiles on an isolated service. The first race ended by forfeit. A second test replayed a winning vault 1 recording at real-time speed against an unfinished Unity player. The latter switched to Defeat automatically. Both records showed the same winner and scores. Only synthetic accounts participated.
- Responsive tests exercised all dashboard sections at 320, 390, 768, 820, 1180 and 1440 pixels. Additional tests populated the Arena with eight verified matches and checked both browsers at 320, 390, 768, 1060 and 1620 pixels. The operator search narrowed the performance report to the selected competitor. Reward edits use the published revision and reject stale writes.
- The [hosted device archive](https://github.com/complexsource/echoheist/actions/runs/49166429101) compiled on macOS. Android APK signature verification confirmed the Android debug certificate and ARM64 version code 27. The iOS payload passed identifier, SDK, version and ARM64 executable checks. It is unsigned. Both builds use `com.complexsource.echoheist` and version 1.0.0.

The [native smoke tests](https://github.com/complexsource/echoheist/actions/runs/49167685949) passed on an Android emulator and an iPhone simulator. They exercised offline onboarding, home, inbox, privacy and data settings, the vault map, sound settings and campaign entry. These jobs used the same Unity source as the final package. The subsequent changes cover dashboard layout and tests. No physical device was operated. The multiplayer evidence comes from Chrome and WebKit, and the test fixture used a controlled clock for some server outcomes.

For an iPhone-to-PC check, use a matching Build 27 service and player on each screen. Confirm that each tester is signed in to a different eligible Google profile. Check that an escape stops the other runner on both Wi-Fi and cellular, inspect the mirrored scores and then try a rematch. The live Build 26 service cannot supply the new Arena endpoints. No production database, tester grant or release setting was changed.

| Local file under Builds/Release100/Arena27 | SHA-256 |
| --- | --- |
| EchoHeist/Android/EchoHeist.apk | `67594a0277a237615b257c73649c79a629e659f96e6730a46baeda12063aa0a0` |
| EchoHeist/iOS/EchoHeist-1.0.0-build27-unsigned.ipa | `4f1df1306a3c98d1f2cde321e4b52d7e344a41b6dfd8305b3f749fc22ab84c1f` |
| EchoHeist-Build27-Hostinger.zip | `838ff97ee0f90cb1530e21ef916d782eb01775b1e4fa8c2023ff3523b83b3d44` |
