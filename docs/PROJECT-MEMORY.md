# Echo Heist project memory

## District encounters · 18 December 2026

[Build 36](BUILD-36.md) on `codex/build-36-district-directors` includes Build 35 and retains rules 13, season 7 and the 150 route measurements. Keep the Build 34 compatibility fixtures. New directed practice and tournament layouts are gated to Build 36. Check player and server hashes after rollout. An unsigned iOS archive and Android debug signature do not authorize distribution.

## Campaign review · 18 December 2026

The candidate is Build 35, Unity 6000.3.18f1, rules 13, local record season 7. The previous revision is Build 34 at 1709fff. The development branch is `codex/build-35-gameplay-evolution`. Public release needs separate approval. The Android candidate is debug-signed and the iOS output is a Unity export. Keep physical-device observations separate from browser and simulation evidence.

Read [Build 35](BUILD-35.md) and [the measured campaign](BUILD-35-ROUTES.csv) before changing geometry, timing, profile persistence or competitive validation.

- The campaign is one Unity C# simulation shared with the hosted WASM verifier and the local service. Start with `game/Assets/Runner/CampaignBook.cs`, `Passage.cs`, `ProfileJournal.cs`, `PassageArt.cs` and `hosting/verifier/DistrictGuide.cs`. The generated dashboard catalogue lives in `hosting/catalogue.mjs`.
- The first 50 IDs, shipped masks and score indexes are permanent. Daily and weekly schedules remain pinned to 50. Append new content with new IDs, then check navigation, recovery, progression, rules, art tables, incentives, editor compatibility, server limits and saved records. The expansion test runs 106 logical stages in an isolated temporary project. It supplies no release art.
- The approved review named seven pickups. Current Burst and Frost Core complete the requested set of nine. Powers use existing inputs. Keep them local to each passage. The seven Echo actions remain available without adding another permanent button.
- Preserve `tests/Runner.Tests/archive12`. Keep the rooftop layout editor's short tapes separate from the extended campaign. Content changes should pass `tests/release_gate.py`, the packaged MariaDB exercise, actual Unity browser input and private phone playtests. Scripts that regenerate proofs need independent review of the resulting diff.
- Avoid comparing competitive times across changed routes. Continue to honor consent, local saves and guest upgrades. Testing uses disposable accounts. Live operations, signing material and publication are outside this review.
