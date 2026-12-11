# Echo Heist deployment and save continuity

The production game is [Echo Heist](https://echoheist.cxsource.tech/). The [API health check](https://apiechoheist.cxsource.tech/health) reports the live game version and rules. The [operator dashboard](https://echoheist.cxsource.tech/admin/) belongs to the game host. The API host serves player endpoints and provider callbacks only.

## Deployments

- [complexsource/echoheist](https://github.com/complexsource/echoheist) uses the original repository history. Hostinger builds the `hosting` directory from `main`. The private npm package is `echoheist`.
- Hostinger lists `echoheist.cxsource.tech` as the primary web app and `apiechoheist.cxsource.tech` as its API alias. Both use the same existing MariaDB database on the parent site. The retired game hostname and its www variant have no DNS records.
- Set `ECHO_ORIGIN` to the game origin without a trailing slash. Keep database and dashboard credentials outside Git. See [hosting settings](../hosting/README.md) for sign-in callbacks and the deployment procedure. Provider sign-in requires registration and credentials before use.
- Maintain the existing mobile identifier `com.complexsource.echoheist`, signing identity and account storage keys across updates. Internal APK and AAB files use a development certificate. The iOS device archive is unsigned.
- Run `python -B hosting/tests/live.py` from the version on the public branch for read-only verification. Use disposable test databases for writes. A candidate can carry a different version and rules from the deployed game.

## Keep progress when changing addresses

**Hosted game.** Use the primary game address for browser shortcuts. The only tester verified their progress there before the old site was retired. Browser-only saves cannot be read by a different origin. Native clients retain their historical account storage key for session continuity. That key is never a network destination.

**GitHub Pages.** The [offline web player](https://complexsource.github.io/echoheist/echo-heist/) and the [1.2 playtest](https://complexsource.github.io/echoheist/echo-heist/1.2/), [two-vault prototype](https://complexsource.github.io/echoheist/runner/) and [portrait prototype](https://complexsource.github.io/echoheist/reactor-zero/) remain playable. The archive is separate from the hosted account service.

Unity indexes web saves by the directory URL. The Pages launchers copy existing Unity preferences from the previous directory only if the new directory is empty. The original stays intact. This requires the same browser profile and available site storage. The two-vault prototype also reads its original local preference key when no new value exists. Preserve these compatibility reads when refreshing Pages. Do not reset browser data during an upgrade.

## Migration checks

On 11 December 2026 the game and API certificates were active. Live checks covered both active origins, cross-origin request restrictions, private API responses and dashboard isolation. Both authoritative nameservers returned NXDOMAIN for the retired address and its www variant. Independent encrypted exports restored successfully to MariaDB 12.3.4 before and after the switch. The saved progress, scores and completed levels matched across both snapshots. Local tests used a disposable database and synthetic saves. Chrome and WebKit restored a paused run at a changed directory, kept subsequent progress, and independently reopened the original run. The simulator tests and package checks do not replace a physical device playtest.
