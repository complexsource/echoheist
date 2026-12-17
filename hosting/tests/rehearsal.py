"""Synthetic database only. Never use a production schema, key, or archive."""
import os,subprocess,tempfile
from pathlib import Path

def exercise(root,db,docker):
    with tempfile.TemporaryDirectory() as temp:
        dest=Path(temp)
        key=dest/'key'
        key.write_bytes(os.urandom(32))
        key.chmod(0o600)
        def invoke(*args,ok=True):
            result=subprocess.run(['node',str(root/'tools/vault-backup.mjs'),*args],
                  capture_output=True,env={**os.environ,'ECHO_FIXTURE_CONTAINER':db,'ECHO_BACKUP_KEY_FILE':str(key)})
            assert (result.returncode==0)==ok,(args[0],result.stderr[:170])
        # Freeze a fixture for comparisons. The test server continues to write
        # service metrics on a timer, even without any connected players.
        docker('exec',db,'sh','-ec',"""
            export MYSQL_PWD="$MARIADB_ROOT_PASSWORD"
            mariadb -uroot -e 'CREATE DATABASE fixture_33'
            mariadb-dump -uroot --single-transaction --hex-blob echoheist >/tmp/frozen.sql
            mariadb -uroot fixture_33 </tmp/frozen.sql
        """)
        invoke('backup',temp,'fixture_33')
        original,=dest.glob('*.ehdb')
        invoke('verify',original)
        corrupted=dest/'corrupt.ehdb'
        blob=original.read_bytes()
        assert b'CREATE TABLE' not in blob
        for i in (7,50,len(blob)-1):
            corrupted.write_bytes(blob[:i]+bytes([blob[i]^1])+blob[i+1:])
            invoke('restore',corrupted,'rehearsal_10000000',ok=False)
        invoke('restore',original,'echoheist',ok=False)
        invoke('restore',original,'rehearsal_10000000')
        invoke('restore',original,'rehearsal_10000000',ok=False)
        def read(name,sql):
            return docker('exec',db,'sh','-ec','export MYSQL_PWD="$MARIADB_ROOT_PASSWORD"; exec mariadb -uroot -NB "$1" -e "$2"','verify',name,sql).splitlines()
        def sums(name):
            tables=read(name,'SHOW TABLES')
            assert len(tables)>10 and all(t.replace('_','').isalnum() for t in tables)
            rows=read(name,'CHECKSUM TABLE '+','.join('`'+t+'`' for t in tables)+' EXTENDED')
            assert len(rows)==len(tables) and all(row.split()[-1].isdigit() for row in rows)
            return {t:row.split()[-1] for t,row in zip(tables,rows)}
        source=sums('fixture_33')
        restored=sums('rehearsal_10000000')
        assert source==restored,[t for t in set(source)|set(restored) if source.get(t)!=restored.get(t)]
        print('PASS authenticated backup, corruption rejection and safe restore with checksums of all',len(source),'tables',flush=True)
