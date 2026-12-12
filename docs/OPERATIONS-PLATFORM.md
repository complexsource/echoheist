# Echo Heist operations platform

Development branch `codex/game-operations-platform` starts at stable commit `02677f5`. The public service, production credentials and player data are outside the development environment. AI, purchases, subscriptions, refunds and external push delivery are excluded. Coin rewards and the in-game inbox remain in scope.

## Acceptance checklist

Only mark a row verified after a reproducible check of the implemented path. Existing functionality is a baseline rather than evidence for newly added functionality.

| Proposal items | Deliverable and acceptance condition | Status |
|---|---|---|
| 1–2 | Stable campaign, authentication, saves, moderation, existing admin and old client compatibility | Baseline, regression required |
| 3–6 | Operator overview, independent service states, role-aware navigation, responsive accessible interface | Open |
| 7–9 | Full handle search, support timeline, authorized recovery and idempotent compensation | Open |
| 10–15 | Actual gameplay, onboarding funnel, vault map, retention, filters, date comparisons, saved reports, exports and offline deduplication | Open |
| 16, 29 | Service and phone reliability, incident alerts and physical device performance | Open |
| 17–19 | First Echo teaching, targeted practice, personal ghosts and contextual debrief | Open |
| 20–22, 36 | Layout authoring, device preview, validation, version-pinned verifier, stage/publish/rollback and Neon Junction measurement | Open |
| 23 | Event calendar, scheduling, time zones, audience and overlap checks | Open |
| 24 | Achievement and reward catalog, credit sources/sinks, grants, reversals, reconciliation | Open |
| 25–26 | Per-version rankings, replay review, tournament entry, finalization, appeals and cancellation | Open |
| 27, 32 | Moderation, least privilege, privacy, audit, migration and backup recovery | Open |
| 28 | Localized in-game inbox with scheduling, mobile preview, read state and expiry | Open |
| 30–31 | Virtual-coin cosmetics, market/audience restrictions and optional solo assistance | Open |
| 33 | Languages, content fallbacks, phone preview and regional availability | Open |
| 35 | Staged qualification, automation, workload isolation, reporting and operational documentation | Open |

External release gates include physical phone input and performance measurements. Integration tests use disposable environments.
