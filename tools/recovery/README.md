# Echo Heist database recovery

These units are for an authorized, isolated Linux worker with network access to the approved database. They are not installed on Hostinger. Nothing runs on the game server. Production access, encryption key custody, retention and a storage destination must be arranged before activation.

## Worker

1. Use Node 24, a compatible MariaDB client, a dedicated unprivileged echo-backup user and a filesystem supporting hard links. Install vault-backup.mjs at /opt/echoheist/tools and the two echo-backup units under /etc/systemd/system. Validate the service and timer with systemd-analyze verify.
2. Put a randomly generated 32-byte binary key in /etc/echo-backup/key and escrow a protected copy separately. Keep a record of key rotations by snapshot date. Losing a key makes corresponding snapshots unrecoverable.
3. Store the connection settings in /etc/echo-backup/client.cnf under [client]. Use a read-only account restricted to this schema and worker. Require verified TLS with the correct CA and hostname or use an isolated local socket. Set ECHO_DATABASE in /etc/echo-backup/database. Root should own all three files with mode 0600. The service passes the key and client file through systemd credentials. Never place them in a Git checkout, hosted ZIP, web directory, or command arguments. Do not set ECHO_FIXTURE_CONTAINER on the worker.
4. Check that all application tables are transactional and that there are no required triggers, routines, external grants or scheduled database events. Snapshots cover the application schema and rows only. Pause schema changes during the snapshot. This implementation buffers the dump and limits it to 256 MiB uncompressed. Reserve working memory outside the game service, alert at 70% of the limit and move to a tested streaming or provider backup before exceeding it.
5. Once authorized, reload systemd, run a single service job, verify and restore the result to an isolated lab, and then enable echo-backup.timer. It runs at 00, 06, 12 and 18 UTC with up to two minutes of jitter. Target recovery point is six hours plus run and copy time. Measure actual recovery time at each rehearsal.
6. Monitor the unit result, /var/lib/echo-backup free space, snapshot age and offsite copies. Alert on any failure, checksum mismatch or age over seven hours. Copy only authenticated ciphertext to approved immutable storage. Verify checksums after transfer. Use approved expiry and erase schedules, including object versions. This code never prunes existing archives. No alerting provider or offsite transfer is configured here.

## Restore rehearsal

Use a separate lab with no production network route. Use a dedicated restore account with permission to create only rehearsal schemas there. Set ECHO_DB_OPTIONS and ECHO_BACKUP_KEY_FILE to protected local files. In a secured shell run the following with an authorized archive and a fresh suffix.

```sh
node tools/vault-backup.mjs verify "$ARCHIVE"
node tools/vault-backup.mjs restore "$ARCHIVE" rehearsal_12345678
```

The CLI authenticates the header and payload before invoking SQL. It only creates fresh databases whose names start with rehearsal_ and end in 8–32 lowercase letters or digits. It refuses an existing name. Leave any failed partial restore isolated and use a fresh name on retry. Compare table counts, checksums against the corresponding snapshot, keys, wallet transactions, rankings and save revisions. Freeze a comparison fixture to avoid false differences from live session or metrics updates.

Before any separately authorized recovery, isolate writes, preserve the current state, account for deletes and revoked consent since the snapshot, invalidate restored sessions and one-use codes, reconcile funds and tournament transactions and test privately with the matching game and verifier. Only a designated operator may approve cutover or rollback. Never re-enable a withdrawn player record or blind-restore an earlier snapshot over new progress.

## Test

`python -B tests/release_gate.py --staging` includes the synthetic Docker rehearsal. Build 33 restored all 61 fixture tables and matched their checksums. Mutating any tested header, payload or authentication tag, using a production-like name, or reusing a restore database was rejected. This does not demonstrate the availability, key escrow or recoverability of the live database.

See [MariaDB dump options](https://mariadb.com/docs/server/clients-and-utilities/backup-restore-and-import-clients/mariadb-dump) and [Node authenticated encryption](https://nodejs.org/api/crypto.html).
