# Echo Heist operations platform

See [Build 26](BUILD-26.md) for independent course authoring, live race rooms, the regional profile policy and current qualification. The original operations checklist follows.

Development branch `codex/game-operations-platform` starts at stable commit `02677f5`. The public service, production credentials and player data are outside the development environment. AI, purchases, subscriptions, refunds and external push delivery are excluded. Coin rewards and the in-game inbox remain in scope.

## Acceptance checklist

The branch uses the existing Unity game, Node service and MariaDB database. The evidence below distinguishes implementation, isolated validation and the remaining release checks. API details, permissions, table ownership, limits and rollback instructions are in [the operations reference](OPERATIONS-API.md).

| Proposal items | Deliverable and acceptance condition | Status |
|---|---|---|
| 1–2 | Campaign, accounts, saves, moderation and previous client contracts | All ten reference routes replay through C# and the deployed WASM verifier. Service regressions cover private saves, conflicts, revocation and deletion. |
| 3–6 | Overview, individual service states, operator roles and responsive navigation | Dashboard browser journeys exercise desktop and 320/390-pixel layouts, launch controls and role checks. |
| 7–9 | Handle and ID search, player history, session recovery and compensation | Timeline access, support-assisted Google account sign-out, refusal for an unrecoverable guest and concurrent grants tested in MariaDB. |
| 10–15 | Gameplay events, onboarding, deck map, retention, date and platform filters, comparisons, saved views and CSV | Opt-in, ingestion, deduplication, anonymous-to-account linkage, cohort calculations and deletion covered by service tests. The dashboard reads the selected vault's real geometry and measurements. |
| 16, 29 | Reliability, incident alerts and phone performance | Server timing, request-error counts and phone frame samples exercised. Physical-device frame pacing, power and thermal behavior require device measurements. |
| 17–19 | First Echo tutorial, targeted practice, personal ghosts and contextual debrief | The deterministic runner completes the drill with exactly one Echo. The packaged Unity journey exercises practice, switching from demonstration to player control and leaving the drill. Existing campaign and personal replay tests remain part of regression coverage. |
| 20–22, 36 | Vault editing, validation, preview, publishing and rollback | A changed Neon Junction crystal position is verified against real inputs. Invalid indices and unsolved routes are rejected. An event retains the verified layout after the practice briefing is withdrawn. |
| 23 | Event calendar, time zones, eligibility and schedule overlap | Integration tests cover conflicting publications, transport in UTC, participation eligibility, active windows and cancellation. |
| 24 | Achievement rules, coin sources and spending, support grants and reconciliation | Verified clears, clean clears, daily challenge credit, duplicate claims, concurrent redemptions, receipts, grant reversal and total reconciliation tested. |
| 25–26 | Versioned rankings, replays, tournament entries, standings, appeals and prizes | Entered and submitted verified races, rejected outdated layouts, reviewed replay positions and timing, settled appeals, retried payouts and cancelled an event. |
| 27, 32 | Moderation, privacy, access controls, audit, database upgrades and recovery | Tested blocks and reports, scoped operator access, MFA, session revocation, change history and restoration from a database with a different player ID collation. |
| 28 | Scheduled in-game notifications, localized text, preview, read state and expiry | Publisher creates, revises and withdraws briefings. The Unity player reads the live feed and opens the associated practice vault. |
| 30–31 | Earnable cosmetic callsigns, regional policy and solo assistance | Wallet tests cover ownership, redemption, equipping and retirement. Policy and gameplay tests cover private defaults, restrictions, difficulty and assisted play. |
| 33 | Languages, fallback and regional availability | Content tests exercise language selection, fallback to English and audience filters. Existing launch controls govern regional online access. |
| 34 | AI, real-money transactions and external notifications | Excluded by the owner. This release uses virtual currency and in-game messages. |
| 35 | Staging, automation, workload isolation and operator documentation | Disposable deployment suite exercises the packed service with one CPU, 1 GiB and a separate reporting pool. Branch and pull-request automation generates fresh gameplay tapes. |

External release gates include physical phone input and performance measurements. Integration tests use disposable environments.
