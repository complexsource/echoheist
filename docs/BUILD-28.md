# Echo Heist 1.0.0 · Build 28

## Player journey

- The first launch asks for an age in whole years. Under 13 stays blocked. A local flag survives restart. A previous age is converted on device to its supported threshold, and older band-only records use their lower bound. A new install or clearing device storage may require another declaration.
- New guests supply a unique username only. The client generates a device credential, and transmits it with the username and the saved age threshold over HTTPS. Existing encrypted names, dates and progress remain readable. No guest email or new guest full name is recorded. Staff editing a username no longer need to supply a name.
- Google uses the same check before authorization and on return. The short-lived encrypted threshold in the additive google_attempt_policy table is bound to the device verifier, expires after 15 minutes and is removed on redemption or cleanup. Finish outstanding OAuth flows before switching releases, or start sign-in again. The server rejects an inconsistent threshold on profile completion.
- New declarations remain precise at ages 13 through 20 to support each configurable integer threshold. All older ages map to 21+. This is self-declaration. It cannot establish identity, legal residence or parental consent.

## Region handling

Product defaults for new private registration and Google entry are 18+ in India, 14+ in Canada, and 13+ in Australia, the UK and US. The Canadian threshold conservatively covers the whole country. Other and unknown locations require 18+ for private registration. These choices are safeguards for testing, subject to publisher and legal review. Keep public competitions disabled until approved. Solo play for eligible players and existing private saves are separate from competition.

The app never asks players to pick a country. For registered Google players, the API intersects the connection country with the closed tester roster or reviewed markets and the dashboard settings. It enforces the strictest age threshold. Each protected request checks for a matching current grant. Unknown or changed countries cannot reuse a previous grant. Explicit terms acceptance, rankings and friend sharing are separate decisions. No new online permissions are switched on by this release.

The server resolves only the country, in memory, from Express req.ip. No external IP requests or GPS. Configure PROXY_HOPS to the validated ingress path length, with incoming forwarding headers overwritten by the trusted proxy, and prevent direct origin access. Check the returned minimum and country on known networks before release. VPNs, mobile routing and privacy relays can misidentify countries. Where verified residence or parental consent is needed, keep the feature closed until separately reviewed.

## Maintenance

Use the monthly [DB-IP Country Lite MMDB](https://db-ip.com/db/download/ip-to-country-lite), distributed unchanged under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). December 2026 unpacked SHA-1 4b021e5c70e810a04ef3eee0eafe85b4b232dd9c. Verify the provider checksum after decompression, replace hosting/release/country.mmdb.gz, pin the packed SHA-256 in hosting/region.mjs and update attribution. Rerun the isolated tests for each database update. The dataset is server-only. Its hash is part of the server fingerprint.

Run hosting/tests/linux.py against the packaged release with --upgrade-db, then with --google-player and ECHO_PLAYER_ENGINES set to 'chrome webkit'. Tests use disposable MariaDB data and signed OAuth fixtures. All test network addresses are request headers injected into the isolated proxy simulator. There is no contact with those addresses.

## Candidate verification, 16 December 2026

Unity 6000.3.18f1 WebGL and the Git deployment build passed. Both suites used the same Hostinger ZIP with SHA-256 d3e88bcd494c5dd3107915940073ed554b04752a9ac480bdc7ec7a1a355fc114. The Git player, rules, dashboard, server and country file matched the tested package.

- The Linux and MariaDB suite reported 34 passing groups. Coverage included a restored schema, invalid ages, duplicate names, five country policies, unknown and changed networks, OAuth age binding, role checks, the tester roster, social isolation, account deletion, all ten levels and Arena.
- Phone-sized Chrome and WebKit passed under-13 restart blocking, restricted solo fallback, Google denial before redirection, username-only payload validation, save and credit retention, guest linking, returning Google sign-in and direct Google signup. The automation used signed Google test tokens in a disposable service.
- No live sign-in, physical handset or real Hostinger ingress was tested for this candidate. No production database change or store submission was made.
