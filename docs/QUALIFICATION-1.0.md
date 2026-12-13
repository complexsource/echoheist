# Echo Heist 1.0.0 qualification

This file preserves the Build 17 baseline. See the [Build 26 qualification and operating guide](BUILD-26.md) for the current development branch.

Internal build 17, reviewed 11 December 2026. The player safety branch includes the campaign, renderer and restricted-service work. Build 15 was superseded after complete route tests uncovered an ambiguous ladder. The last recorded public check was 1.6.0 with rules 6. No live changes, store uploads or store signatures are implied by these checks.

## Promotion decisions

| Blueprint phase | Evidence on this branch | Evidence or work still required |
| --- | --- | --- |
| 0. Baseline | Recorded the reference commit, save keys, input hashes, version counters and store identity. Reproduced the web export, Android device build, iOS export and Mac archive. Rehearsed a disposable database restore. | Verify retained historical profiles on actual installs, repeat rollback on protected staging and confirm provider and release-key custody. |
| 1. First escape | Faster guest start, optional split exercise, hints, map and checkpoint practice, unranked one-life recovery and replay regression tests. | Observe new players in vaults 1–3. Verify touch loss, camera occlusion, precise pressure-pad teaching, visibility, motion and comprehension on real phones. The exercise uses recorded movement and floor markers. The cache route now works in every vault. Observe how first-time players discover it. |
| 2. Full campaign | Ten standard and ten alternate escapes. Legacy inputs, 30 difficulty pairs, 50 mastery goals, 24 badges, 110 bonus runs, 30 weekly legs, mobile browser layouts and offline upgrade tested. | Observe route choice, hazard tells and difficulty in all vaults on real touchscreens. Validate installed upgrades with historical unlocks and local bests. Review success rates and adjust pars before promotion. Glass Harbor and Observatory are later expansions. |
| 3. Trust and operations | Restricted public policy, named staff and MFA, moderated reports, mutual blocking, private rankings, sharing history, withdrawal, account deletion and recovery tests in isolated staging. The Unity player can change sharing, revoke sessions, compare saves, report and block. Two-browser restore and offline reconnection passed in Chrome and WebKit. | Validate controls and recovery on phones. Integrate approved age and guardian paths, identity, email, support and appeals. Validate the entitlement ledger, independent audit, signed manifests, two-person promotion and production backups. |
| 4. Limited release | Today, one free swap, daily practice, visit protection, weekly and seasonal rewards work offline. No public experiment started. | Qualify retention, moderated duels, optional telemetry, opt-ins and support. Obtain legal and store clearance, then validate the cosmetic offer, receipts, refunds, restores, rewarded placement and duplicate prevention in a sandbox. Observe two weekly resets and real cohorts. |
| 5. Public release | Proposed markets and legal checklist recorded separately. | Complete localized content, accessibility, data disclosures, ratings, support staffing, on-call responsibility, signed store reviews, progressive rollout and recovery rehearsal. |

No stage is approved for public promotion. Live races remain conditional on the demand and reliability decisions in the blueprint. The admin policy intentionally has no working commerce activation switch. Keep new sign-ins, advertising and purchases off while these reviews are open.

## First-time player session

Use a spare device or separate test profile. Preserve existing saves. Start offline, without explaining the split or pointing at a control. Ask the player to escape. Record only the build, phone class, OS, orientation, elapsed times, missed actions and observable difficulty unless a separate research consent process permits more. Use adult volunteers for the initial pass. Do not collect names, exact dates of birth or player identifiers.

1. Observe opening Home, choosing Play, finding the first crystal and leaving the ladder. Check both thumb areas at spawn and after reversing direction.
2. Observe the first Echo attempt and ask the player to explain which part of their movement will repeat. Track the time to first successful split. Record any coaching. Repeat on the optional second vault and mandatory third-vault pair.
3. Trigger two similar losses, open Hint and Practice, return to the pending attempt and exhaust Normal lives. Verify one Continue, then suspend and reopen. Check preserved pickups and one remaining life. Confirm that a continued win cannot enter rankings, set a personal best or grant repeat earnings.
4. On a separate attempt, deliberately release a finger outside the control and rotate during simultaneous movement and jump. Test dash, ladder exit, incoming call or app switch, large controls, mirroring, low opacity and reduced motion. Record missing releases or concealed landings. Repeat in both landscape directions.
5. Upgrade a non-production profile from the previous build. Compare level unlocks, mastery, bests, trophies, outfits, settings and recordings. Confirm a cancelled deletion has no effect. Use only disposable accounts for destructive checks.

## Device and service measurements

Cover compact, 16 Pro and large iPhones plus older low-memory, mainstream and high-refresh Android phones. Include supported tablets and Safari and Chrome. Record model class, OS, build, power mode, network, thermal state, frame timing and test duration. Separate simulator and real-device results.

Use the blueprint targets of under four seconds to a usable local Home on a mid-tier phone, under one second for a loaded restart, 95% of frames within 18 ms at 60 fps or 35 ms at 30 fps, and p95 visible touch reaction under 100 ms. Verify no sustained memory growth across 20 vault cycles and compare heat and battery after 30 minutes. Use a high-speed recording for touch latency. Browser timing and managed allocation checks cannot substitute for these measurements.

Before rollout, test a regionally representative service under twice the estimated peak, including event reset, queue delay, slow replay verification and database interruption. Measure p95 reads against 400 ms excluding downloads and verification. Restore into an isolated target, reapply deletion and revocation decisions before serving traffic, compare records and rehearse rollback. Never restore the synthetic test dump to a live database.

## Evidence links

See [release evidence](RELEASE-1.0.md), [launch market review](LAUNCH-MARKETS.md) and [operations instructions](../hosting/README.md). Keep authentication secrets, signing keys, raw device identifiers and production records out of Git and QA logs.
