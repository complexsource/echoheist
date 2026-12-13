# Echo Heist 1.0.0 · Build 24

Branch `codex/game-operations-platform` adds game operations to the existing Unity client, Hostinger service and MariaDB schema. `main` was at `02677f5` when development began. Qualification used disposable accounts and databases. The branch was not deployed to the public service.

## What operators and players can do

| Area | Delivered experience |
|---|---|
| Player support | Find a handle or player ID, inspect consented gameplay and moderation history, close a linked account's sessions, grant virtual coins and trace or reverse an eligible support grant. |
| Analytics | Inspect service availability, account onboarding, returning players, gameplay outcomes, frame timing and deck activity. Filter by date, build, platform, vault and difficulty. Save a browser view or export daily totals. |
| Content | Schedule translated briefings, hints, practice layouts and challenges. Preview real vault geometry, verify a winning route and publish, withdraw or return to an earlier revision. |
| Rewards | Configure verified-clear awards and multi-day objectives. Review participation, balances and coin movement. Players can redeem and equip cosmetic callsigns. |
| Competition | Schedule events, enroll eligible players, accept verified replays, view standings, scrub replay evidence, handle appeals and settle prizes. A later vault edit cannot change an existing tournament. |
| Mobile game | Play a guided Echo demonstration, take control and repeat it. Open the Field Inbox, mark a revision read, jump into featured practice and manage optional gameplay measurements. Inbox read markers are stored per profile on each device. |
| Operations | Role-specific dashboard navigation, authenticated sessions and MFA, scoped audit records, release-policy controls, reporting isolation, explicit retention and service alerts. |

## Validation

| Check | Result |
|---|---|
| Shared C# simulation | All ten campaign routes and alternate escapes, inputs, ladder contacts, jumps, checkpoints, cosmetics, progression and scoring passed. The deterministic Echo demonstration solved the two-pad exercise. A 180,000-tick randomized loop allocated zero managed bytes. |
| Server and data | Repeated migrations on restored legacy collation, score/time parity through WebAssembly, duplicate suppression, opt-in and erasure, wallet race conditions, event settlement, layout proof, appeal handling, MFA, role limits, session revocation, account deletion and a database restore passed. |
| Dashboard | Tested real database-backed screens in Chrome and WebKit at desktop width and 390/320-pixel mobile widths. Exercised report selection, deck-map inspection, CSV download, layout editing and replay preview, policy changes and audit filters. |
| Packaged Unity web client | Chrome and WebKit exercised age entry, guest registration, persistent player ID, reward retention, guest-to-Google upgrade, returning players and restoring the previous save. OAuth tests used an isolated signed Google identity fixture. Both engines also exercised a published practice briefing, the touch controls for the Echo drill and confirmed withdrawal of optional analytics. |
| Deployment package | SHA-256 `ea143ec4ca717c601f60de2b84d673df229b354de241d037511ba1bd44b77a0d`. Isolated release fingerprints were `2f977f4082fa06d71cb3` for the player and `dbb8bc30875b4c88b9a5` for the server, with gameplay rules v7. |
| Performance | Node 24 ran with one CPU and a 1 GiB container limit. One 24-request sample at concurrency four had a median of 51.3 ms and p95 of 88.4 ms. Memory measured 326.2 MiB at the end of that suite. These are local observations on a small fixture. |
| Android package | ARM64 APK SHA-256 `0573afdf6a14cae4f36dcff4e586e076992169f10ddf94c9e889abfd97ce1fbc`. Android SDK `apksigner` verified its v2 signature and identified the Android Debug test certificate. |
| Dependency checks | npm reported zero known vulnerabilities in the production dependency audit at the time of this run. |
| Concurrent play | Eight clients submitted 128 reads against the packaged service. Median latency was 37.4 ms, p95 was 63.6 ms and the slowest was 76 ms. Simultaneous saves, sharing changes, account linking and daily check-in passed their consistency checks. |
| Rendered campaign | The bundled Unity client played all ten route guides to completion in Chrome with the expected level scores. Changing guide speed and taking over preserved the player's campaign. The authenticated guest wallet returned real catalog items in both Chrome and WebKit. |
| Desktop rendering sample | Chrome on an Intel GPU rendered at 1688 × 780. Median / p95 frame intervals were 16.7 / 17.2 ms in the default mode and 33.3 / 34.1 ms in battery mode. Both captures lasted about 5.3 seconds. Audio playback and mute also passed. |
| Android native journey | The Android 15 emulator launched the APK, accepted age input, entered offline guest play, retained that choice on restart, opened the Field Inbox and settings and entered the campaign. The final test isolates virtual Ethernet as well as cellular and Wi-Fi. [Android run](https://github.com/complexsource/echoheist/actions/runs/49021837657) |
| iOS device package | The hosted Mac compiled the unsigned device archive. Verified the ARM64 game and Unity framework, bundle ID, version, build number, Google return scheme and executable permissions. Unsigned IPA SHA-256 `f17de387e15b74b6fd11c8a64136d644397bd5a9a676b6c62188f207968d7634`. [Mac archive](https://github.com/complexsource/echoheist/actions/runs/49020533193) |
| iOS native journey | The iPhone simulator passed native age entry, guest choice, restart, the Field Inbox, gameplay data settings and campaign entry. The Android result in this combined run was superseded by the successful isolated Android run above. [iPhone simulator job](https://github.com/complexsource/echoheist/actions/runs/49020680303/job/150781316196) |
| Independent CI | A clean hosted Ubuntu runner generated its own reference inputs, deployed the Git checkout and passed the gameplay, database and dashboard qualification suite. [CI results](https://github.com/complexsource/echoheist/actions/runs/49023525033) |

## Release boundaries

Public rankings and tournaments use the existing regional eligibility, privacy and sharing policy. No real player or live provider credential was used in the isolated tests. The production hosting environment, physical mobile performance and app-store signing require separate release validation. The requested scope excludes AI, paid purchases, subscriptions, customer refunds and external push notifications. The in-game wallet and Inbox have independent server APIs.

Build 24 was not played on a physical phone during qualification. Windows reported Bluetooth entries for an iPhone. No USB Apple device or Android debugging target was available. The simulator and browser results do not measure physical haptics, temperature or battery drain.

The [implementation checklist](OPERATIONS-PLATFORM.md) and [API and database reference](OPERATIONS-API.md) describe the acceptance criteria, operating limits and rollback procedure.

## Dashboard review on the development branch

The dashboard qualification runs the packaged React client against Express and an isolated MariaDB database. Chrome and WebKit visit Overview, Gameplay analytics, Content studio, Tournaments, Coins & rewards, Rankings, Players, Reports, Launch policy, Service health and Activity log at 320, 390, 768, 820, 1180 and 1440 CSS pixels. The test checks document overflow, navigation, alignment of the content library and editor, and mobile browsing within the library.

The browser journeys cover player search, a private identity reveal, profile editing, account suspension and reactivation, cancellation and confirmation of deletion, and keyboard entry and dismissal of the player dialog. They also exercise paged activity, content search and publication, withdrawal, tournament cancellation, reward creation, report filters, 30-day CSV contents, persisted launch settings, activity filters and logout.

The database checks use disposable accounts, configured operator roles and isolated identity providers. They cover case-insensitive username collisions, stale revisions, retained sessions, access denial, ranking and friendship visibility, pagination across simultaneous events, complete player erasure and the survival of unrelated records. The migration runs twice against a restored player table with a different collation. The suite separately exercises replay verification across all ten vaults.

Run `python -B -u hosting/tests/linux.py --repo --upgrade-db` with Docker, the reference replay inputs, Playwright Chrome and WebKit, and `ECHO_DASHBOARD_QA=1`. The tests write responsive Content Studio screenshots and sample CSV exports under `Builds/Release100`. Browser viewport results cover layout and interaction. Physical phone, assistive-technology and production-scale load acceptance are separate checks.
