# Echo Heist operations

## Release and storage

The Unity Android, iOS and WebGL players share the C# simulation. Existing campaign runs use rules version 7. Build 24 introduced published field layouts. Build 26 adds independent courses and timed costume selections. Set the minimum build to 26 or higher for either feature. The Node service uses the same simulation compiled to WebAssembly for replay verification. The dashboard is bundled React served by the existing Hostinger application. Cookies, operator MFA, API origin validation and account admission use the existing hosting configuration.

Start the application with the existing database settings. Startup creates the new InnoDB tables through the existing initializer. It preserves player IDs, registration data, save slots and score keys. The two initial callsigns are redeemable items. Their seed statements run idempotently. A player earns event coins in the online ledger. Existing solo credits, offline purchases and cloud-save revisions keep their existing meaning.

The game connection pool allows four connections. Heavy gameplay reports have a separate single connection and three waiting slots. Each report reads a consistent read-only transaction. Service health writes one batch of counters every 30 seconds. A report can flush the latest partial minute. Each area has a fixed name, so URLs, request bodies, email addresses and access keys never enter the counters.

## Operator screens

| Screen | Operator tasks | Access |
|---|---|---|
| Overview | Review account activity, saves, records, availability and personal sign-ins | Authenticated operator |
| Gameplay analytics | Select dates, platform, vault, difficulty and build. Compare the preceding period, inspect daily totals, return rates and deck activity. Export daily CSV or save filters in the current browser | Analyst, publisher, security |
| Service health | Inspect hourly requests, rejections, errors, average and peak response times. Follow repeated-error and slowdown alerts | Analyst, publisher, security |
| Content studio | Write announcements, hints, featured practice and achievement challenges. Edit translations, preview layouts, save draft revisions, publish, withdraw or restore a previous revision | Publisher, security |
| Tournaments | Schedule a tournament, choose a vault, rules, difficulty, time window and prize. Inspect entries and results. Resolve appeals and finalize or cancel | Publisher or security manages events. Moderator or security reviews results and recordings |
| Coins & rewards | Change future first-clear and clean-clear awards, publish or retire redeemable callsigns, inspect coin sources, spending and challenge participation | Publisher, security |
| Rankings | Review score or time for campaign, daily and weekly boards, including stored older rules versions | Authenticated operator |
| Players | Find a registered username or ID, inspect recent gameplay and moderation history, review coin receipts | Support, moderator, security. Security can credit or reverse eligible grants and close sessions for a Google-linked player |
| Reports, launch policy and activity log | Review reports, narrow release settings, inspect history by action type | Existing role limits apply. Security can view all audit sources |

## Public and player APIs

| Method and path | Contract |
|---|---|
| GET /api/registration/status | Profile availability, Google readiness and the current connection’s minimum profile age. The server checks again on submission. |
| POST /api/registration/guest | Send username, capped age and a secret guestKey. A known guestKey alone restores the same guest. Guest names and email are discarded. Duplicate usernames return 409. |
| GET /api/access/status | Profile mode returns at most one eligible competition market with its age floor. A region restriction leaves private progress available. |
| POST /api/access/region | Submit accept=true and the current policy revision. Any submitted country must match the connection. Requires a registered, unsuspended Google session. The encrypted registration supplies the self-declared age. A grant expires after 30 days or earlier on policy change or revocation. |
| POST /api/duel | Two eligible friends join the same vault on Normal. Send id, level and action. Include the room for poll, finish and leave. Poll sends count, finish sends a replay tape. See [race timing and privacy](BUILD-26.md). |
| GET /api/content | Requires platform and build. Locale defaults to en. Returns scheduled, published revisions visible at server time. Translation fallback tries exact locale, base language and English. No registration needed |
| POST /api/measurement | The client opts in and sends a private stream, consent value 1 and up to 40 typed events. Unique event IDs deduplicate retries. A valid session can link the stream to a player. Known registered minors cannot link gameplay activity |
| DELETE /api/measurement | The same private stream authorizes erasure. Pending late uploads receive 410. This works after sign-out |
| GET /api/wallet | Returns the current player's balance, owned and available callsigns and the latest twenty receipts |
| POST /api/wallet | Redeem or equip a SKU. A redemption includes the displayed price. The server verifies funds, locks the player row, writes the debit and grants ownership atomically |
| GET /api/tournaments | Requires event eligibility, ranking consent, Google linkage and an unrestricted player. Lists current events and the player's recent finished events. An optional id requests standings. Blocking and eligibility filter visible rivals |
| POST /api/tournaments | Enter an open event or submit one review request. Entry closes at the server deadline. Appeals remain open for 24 hours after it |
| POST /api/tournaments/run | Submit a replay for a pinned field layout. The server checks entry, revision, time window and rules before accepting score and duration from its simulation |
| POST /api/race | Existing campaign replay submission also awards eligible achievements. A verified run can update an entered standard-layout tournament. Field trials use their own endpoint |

## Operator APIs

All paths below start with `/admin/data/`. Reads require an active operator session. POST requests also require the configured origin and the existing X-Echo-Admin header. The isolated test bootstrap remains local to explicitly recognized test environments.

| Path | Contract |
|---|---|
| analytics | GET a UTC range of up to 90 days. Returns events, unique participants, day totals, the preceding period, retention horizons, frame samples and deck counts |
| players | GET the player directory. Search by username or player ID with `q`, filter by `type` and `status`, and page with `offset`. Each response includes up to 20 rows and a `more` flag |
| player | GET a support profile by ID. Returns account state, latest recorded login, campaign progress, achievements, verified records, operational campaign ranking, tournament entries, challenge participation, gameplay timeline and wallet. Covers available cloud data and opted-in measurements |
| player-history | GET older retained gameplay events for one player. Pass the player ID and the opaque `nextHistory` cursor supplied by the profile or preceding page. Pages hold up to 100 events in stable order across devices |
| player-identity | POST `{id}` as a security operator to reveal registered full name, email and age where held. Each successful reveal creates an audit entry. Age is labeled at registration, capped at 21+ for new profiles |
| player-change | POST `id`, `action`, expected `revision` and a listed `reason` as a security operator. Supported actions are edit, suspend, reactivate and delete. Edit accepts the public username and optionally the registered full name. Permanent deletion requires a matching `confirmId`. A conflict returns 409 and requires refreshing the profile |
| lock-sessions | POST a Google-linked player ID and a support reason. Closes sessions and expires outstanding recovery codes. The player signs in through their linked provider |
| service-health | GET the last hour of aggregate service statistics and current alerts |
| content | GET an index or the revision history of one channel. POST draft, publish or withdraw with both expected draft and live revisions, plus a change reason. Publish an older saved revision to roll back |
| layout | POST a vault and bounded layout edits. Request a trace to verify a winning route. The built-in route is the default proof. An operator can supply a recorded input tape |
| recording | GET a tournament entry by tournament ID and player ID. Re-simulates the stored inputs and returns geometry, sampled positions, verified score and elapsed time for the review scrubber |
| economy | GET the catalog, award rules, flow totals and audit history. POST item or rules changes using optimistic revisions |
| adjust-wallet | POST one positive support grant with a per-action request ID, or reverse a specific unspent support grant. Both actions are idempotent and require a reason |
| tournaments | GET calendar, field layouts, entries and history. POST draft, publish, review, settle or cancel with the expected revision and reason |
| board | GET rankings. Optional version selects an archived rule set. The player's existing board defaults to current rules |
| audit | GET with an area filter for operator, support, content, tournament, reward, launch or moderation activity. The original moderation-only response remains available to existing callers |

## Rules and limits

- The additive `player_control` table tracks suspension, account-management revision and the last successful authentication. The game already tracked activity separately. Older accounts acquire a login timestamp on their next sign-in.
- Suspension closes active sessions and outstanding invitations. It prevents new game sessions and excludes the account from shared rankings and tournament adjudication. Reactivation restores sign-in and retains the player's records. Verified provider addresses and age declarations are read-only in the staff profile.
- In-game deletion, guest credential deletion, recovery-code deletion and staff deletion use the same database transaction. Linked gameplay streams, outstanding provider returns, social relationships and account-owned records are removed. A temporary digest suppresses late measurement batches. Retained safety and staff actions lose their link to the erased account. Reviewed free-text notes are redacted on affected records. The other participant and the event itself retain their records. Server deletion cannot erase a separate offline save or rewrite an existing backup.
- The security audit records the operator, time, action and reason for account management. Preset reasons avoid logging private profile values. Private identity details never appear in the searchable player directory or the ordinary support response.

- Raw gameplay and frame samples expire after 90 days. Device queues hold 160 events and send them in batches. Removing consent clears the local queue and requests deletion. Offline erasure retries on reconnect. Stream secrets do not appear in the offline event queue or admin reports.
- A run start, a clear and a leaderboard improvement are different events. Gameplay charts use opted-in players or devices. Cohorts start on a player's first observed run in the retained data. D1, D7 and D30 count players returning on that exact UTC day after the full day has elapsed. The dashboard compares the same filters over two equal-length ranges. A preceding period outside retention can be incomplete.
- Frame measurements report foreground gameplay against the active 30 or 60 FPS target. They exclude long suspensions. Server timing is recorded independently. These reports give observations about devices that opted in.
- Changes to a practice vault can reposition crystals, ladders, traps and platform edges. Foundation and lift edges are fixed. A draft may be revised freely. Publication requires a replay that reaches the exit using those exact edits. New kinds of objects or character abilities need a new Unity release.
- A tournament using an edited layout stores its own revision and layout data. Changing or withdrawing the practice briefing does not change a running event. The scoreboard retains the best verified score, breaking ties by duration and player ID. Up to 128 players can enter. Settlement awards the winner once and requires closed appeals.
- Challenge rewards can require clears, clean clears or clears using Echo on distinct UTC days. A replay cannot earn a second qualifying day on the same date. Once participation begins, objectives, prizes and dates are immutable. Text and translations can still be revised.
- Each coin mutation, entitlement and tournament award is scoped to a player. The ledger is the source of the balance. Spending cannot take it below zero. Retirement of a callsign prevents new redemptions while owners retain access.
- Regional release controls apply to multiplayer. Public information, local practice, optional measurements, private saves and restricted competition have separate access paths. Optional paid services and external notifications are outside this release.

## Build and qualification

Use the feature branch and fresh candidate directories. Export with `tools/export-candidate.ps1` and build the hosting ZIP with `hosting/package.py --web <export> --output <zip> --sync`. The Git deployment checks the client and verifier manifests before serving them. To undo an unpublished candidate, deploy the previously qualified release packs and application together. Preserve the additive schema and ledger throughout rollback.

Run `hosting/tests/linux.py --repo --upgrade-db` with the local Playwright dependencies. Set `ECHO_DASHBOARD_QA=1` for desktop and phone-width admin journeys. Set `ECHO_WEBKIT_WS` when using a compatible WebKit service and `ECHO_TEST_PORT` for an independent loopback installation. Use `--ops-player` and `ECHO_PLAYER_ENGINES="chrome webkit"` for the Unity inbox and controls journey. These harnesses use disposable MariaDB and Node containers. The physical-device gate and release evidence are tracked in the implementation checklist.
