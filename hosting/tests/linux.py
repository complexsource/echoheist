"""Install the exact deployment ZIP in temporary, isolated containers. No Hostinger access required."""
import hashlib,http.client,json,os,secrets,subprocess,sys,time
from pathlib import Path
root=Path(__file__).resolve().parents[2]
pkg=root/'Builds/Hosting17/EchoHeist-Hostinger.zip'
if not __debug__: raise RuntimeError('Run this test without Python optimization')
pkg.parent.mkdir(parents=True,exist_ok=True)
tapes=Path(os.environ.get('ECHO_TEST_TAPES',root/'Builds/Link16'))
expected=json.loads((root/'tests/Runner.Tests/routes-v9.json').read_text())
port=int(os.environ.get('ECHO_TEST_PORT',18772))
if not 1024<=port<=65534:raise ValueError('Invalid loopback test port')
repo='--repo' in sys.argv
if '--package' in sys.argv:
    if repo:raise ValueError('Choose one deployment source')
    import zipfile
    pkg=Path(sys.argv[sys.argv.index('--package')+1]).resolve(strict=True)
    with zipfile.ZipFile(pkg) as artifact:
        assert artifact.testzip() is None
        assert artifact.read('release/country.mmdb.gz')==(root/'hosting/release/country.mmdb.gz').read_bytes()
        for f in ('server.js','schema.sql','accounts.mjs','db.mjs','server.mjs','endpoints.mjs','admin.mjs','competition.mjs','arena.mjs',
                  'launch.mjs','eligibility.mjs','region.mjs','notices.mjs','email.mjs','operators.mjs','safety.mjs','sharing.mjs','providers.mjs','registration.mjs'):
            assert artifact.read(f).replace(b'\r\n',b'\n')==(root/'hosting'/f).read_bytes().replace(b'\r\n',b'\n'), f
    print('Testing deployment',hashlib.sha256(pkg.read_bytes()).hexdigest(),flush=True)
if repo:
    pkg=pkg.with_name(f'Git-checkout-{port}.zip')
    subprocess.run(['git','archive','--format=zip','--output',str(pkg),'HEAD:hosting'],cwd=root,check=True)
origin='https://staging.echo.invalid'
suffix=secrets.token_hex(4)
net='echo-test-'+suffix
db='echo-db-'+suffix
app='echo-app-'+suffix
key=secrets.token_urlsafe(32)
pwd=secrets.token_hex(32)
env={**os.environ,'MARIADB_ROOT_PASSWORD':secrets.token_hex(32),'MARIADB_PASSWORD':pwd,'DB_PASSWORD':pwd,'ADMIN_KEY_HASH':hashlib.sha256(key.encode()).hexdigest().upper()}
def docker(*args,check=True):
    p=subprocess.run(['docker',*args],env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)
    if check and p.returncode:raise RuntimeError('Docker '+args[0]+' failed. '+p.stdout[-400:].replace(pwd,'[redacted]'))
    return p.stdout.strip()
def req(method,path,body=None,headers=None,port=port):
    c=http.client.HTTPConnection('127.0.0.1',port,timeout=10)
    h={'X-Echo-Rules':'12','Host':'staging.echo.invalid','Origin':origin,'X-Forwarded-Proto':'https','X-Forwarded-For':'192.0.2.15','Content-Type':'application/json',**(headers or {})}
    if h.get('X-Echo-Rules') is None:h.pop('X-Echo-Rules')
    c.request(method,path,body if isinstance(body,bytes) else json.dumps(body) if body is not None else None,h)
    r=c.getresponse()
    result=r.status,r.read(),r.headers
    c.close()
    return result
# Busy development machines can exhaust Docker's automatic network pool.
subnet=os.environ.get('ECHO_TEST_SUBNET')
docker('network','create',*(['--subnet',subnet] if subnet else []),net)
try:
    docker('run','--rm','--network',net,'--name',db,'-e','MARIADB_ROOT_PASSWORD','-e','MARIADB_USER=echo','-e','MARIADB_DATABASE=echoheist','-e','MARIADB_PASSWORD','-d','mariadb:11.4')
    docker('run','--rm','--network',net,'--name',app,'-p',f'127.0.0.1:{port}:3000','-p',f'127.0.0.1:{port+1}:3001','--cpus=1','--memory=1g',
      '-e','DB_HOST='+db,'-e','DB_NAME=echoheist','-e','DB_USER=echo','-e','DB_PASSWORD','-e','ADMIN_KEY_HASH',
      '-e','NODE_ENV=production','-e','ECHO_ISOLATED_TEST=1','-e','ECHO_ORIGIN='+origin,'-w','/app','-d','node:24-bookworm','sleep','900')
    docker('cp',str(pkg),app+':/tmp/echo.zip')
    install='unzip -q /tmp/echo.zip && npm ci --omit=dev --no-fund --ignore-scripts --fetch-retries=2 && node --version'
    print(docker('exec',app,'sh','-ec',install+(' && npm run build' if repo else ''))[-260:],flush=True)
    for i in range(60):
        if docker('exec',db,'sh','-c','healthcheck.sh --connect --innodb_initialized >/dev/null && echo READY',check=False)=='READY':break
        time.sleep(1)
    # Reproduce a restore where existing IDs and the new server default differ.
    # Use the real players DDL and initializer. Leave the synthetic account table empty.
    if '--upgrade-db' in sys.argv:
        docker('exec',app,'node','--input-type=module','-e',"""
          import {readFileSync} from 'node:fs';
          import {pool,init,query} from './db.mjs';
          const [db]=await query('SELECT @@collation_database AS currentDefault');
          const wanted=db.currentDefault==='utf8mb4_unicode_ci'?'utf8mb4_bin':'utf8mb4_unicode_ci';
          await pool.query(readFileSync('schema.sql','utf8').split(';')[0]+' DEFAULT CHARACTER SET utf8mb4 COLLATE '+wanted);
          await init(); await init();
          const [child]=await query("SELECT COLLATION_NAME AS actual FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='player_sharing' AND COLUMN_NAME='id'");
          if(child?.actual!==wanted)throw Error('New ID collation does not match legacy player table');
          await pool.end();
        """)
        print('PASS repeated upgrade with a restored player collation',flush=True)
    email_ui='--email-player' in sys.argv
    if email_ui:
        docker('cp',str(root/'hosting/tests/player_mail_fixture.mjs'),app+':/app/player-mail-fixture.mjs')
    google_ui='--google-player' in sys.argv
    if google_ui:
        docker('cp',str(root/'hosting/tests/player_google_fixture.mjs'),app+':/app/player-google-fixture.mjs')
    node_start=('node --import ./player-google-fixture.mjs server.js' if google_ui else
                'node --import ./player-mail-fixture.mjs server.js' if email_ui else 'node server.js')
    if '--capacity-only' in sys.argv:
        node_start='ECHO_PROFILE_REGISTRATION=reviewed ECHO_PROFILE_KEY=$(openssl rand -hex 32) node server.js'
    docker('exec','-d',app,'sh','-c',node_start+' >/tmp/start.log 2>&1')
    for i in range(80):
        try:
            if req('GET','/health')[0]==200:break
        except OSError:pass
        time.sleep(1)
    else:raise RuntimeError(docker('exec',app,'tail','-c','450','/tmp/start.log').replace(pwd,'[redacted]'))
    def check_regions():
        docker('cp',str(root/'hosting/tests/region.mjs'),app+':/app/test-region.mjs')
        docker('cp',str(tapes/'2.tape'),app+':/app/duel.tape')
        print(docker('exec',app,'node','test-region.mjs','--closed'),flush=True)
        print(docker('exec',app,'node','test-region.mjs'),flush=True)
    if '--arena-only' in sys.argv:
        check_regions()
        sys.exit(0)
    if '--capacity-only' in sys.argv:
        from capacity import exercise
        try:
            exercise(req,tapes,expected)
        finally:
            log=docker('exec',app,'tail','-n','50','/tmp/start.log')
            for line in set(log.splitlines()):
                if line.startswith('Server error '):print(line[:80],flush=True)
        assert 'Server error ' not in log
        print(docker('stats','--no-stream','--format','{{.MemUsage}}',app),flush=True)
        sys.exit(0)
    if '--contention-only' in sys.argv:
        from concurrent_players import exercise
        exercise(req)
        sys.exit(0)
    if google_ui:
        from player_ui import exercise
        exercise(req,root,google=True)
        sys.exit(0)
    if '--ops-player' in sys.argv:
        a,_,h=req('POST','/admin/data/login',{'key':key},{'X-Echo-Admin':'1'})
        assert a==204
        admin={'Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'}
        now=int(time.time())
        course={'format':1,'start':210,'gate':1340,'theme':1,'dashMs':950,'echoMs':4800,'edits':[],
            'rows':[{'left':126 if i else 0,'right':1546 if i else 1672,'ladder':(1290 if i%2 else 310) if i else 0,
                     'crystal':620 if i%2 else 950,'hazard':0,'guard':0,'surface':0} for i in range(3)]}
        seed={'id':'field-briefing','reason':'Unity client qualification','revision':0,'live':None,'action':'draft','payload':{
          'kind':'practice','level':2,'start':now-10,'end':now+1800,'minBuild':26,'platform':'web',
          'layout':course,'copy':{'en':{'title':'Junction route','body':'Try the upper deck and return by the west ladder.'}}}}
        assert req('POST','/admin/data/content',seed,admin)[0]==200
        assert req('POST','/admin/data/content',{**seed,'action':'publish','target':1,'revision':1},admin)[0]==200
        os.environ['ECHO_PLAYER_SCENARIOS']='field-inbox'
        os.environ['ECHO_CUSTOM_TEST']='1'
        from player_ui import exercise
        exercise(req,root)
        data=json.loads(req('GET','/admin/data/analytics',headers=admin)[1])
        assert not data['totals'], 'Opted-out gameplay must be erased'
        sys.exit(0)
    if '--player-only' in sys.argv or email_ui:
        from player_ui import exercise
        exercise(req,root,mail_container=app if email_ui else None)
        sys.exit(0)
    if '--dashboard-only' in sys.argv or os.environ.get('ECHO_DASHBOARD_QA')=='1':
        from operations_ui import exercise_ui
        exercise_ui(req,origin,key,empty_studio=True)
        if "--dashboard-only" in sys.argv:sys.exit(0)
    status,body,meta=req('GET','/release.json')
    assert status==200 and meta['Cache-Control']=='no-store'
    release=json.loads(body)
    assert set(release)=={'version','rules','server','player'} and release['rules']==12
    assert release['version']=='1.0.0' and len(release['server'])==len(release['player'])==20
    print('PASS release fingerprints',release,flush=True)
    assert req('GET','/health',headers={'Host':'other.example'})[0]==403
    # A stale proxy entry must never serve the game or admin UI on the retired host.
    retired = 'play.cxsource.tech'
    for route in ('/', '/health', '/api/me', '/admin/'):
        assert req('GET', route, headers={'Host':retired})[0] == 403
    assert req('GET','/api/me',headers={'Host':'apiechoheist.cxsource.tech','Origin':'https://'+retired})[0] == 403
    assert req('GET','/',headers={'X-Forwarded-Proto':'http'})[0]==308
    assert req('POST','/api/guest',{},headers={'X-Forwarded-Proto':'http'})[0]==403
    assert req('POST','/api/guest',{},headers={'Origin':'https://other.example'})[0]==403
    assert req('GET','/admin/data/overview')[0]==401
    a,_,h=req('POST','/admin/data/login',{'key':key},{'X-Echo-Admin':'1'})
    assert a==204 and all(x in h['Set-Cookie'] for x in ['__Host-','Secure','HttpOnly','SameSite=Strict'])
    status,overview,_=req('GET','/admin/data/overview',headers={'Cookie':h['Set-Cookie'].split(';')[0]})
    assert status==200 and json.loads(overview)['previousRecords']==0
    home=req('GET','/')[1]
    assert b"src='/hub.js'" in home
    for path in ['/admin/','/admin/admin.js','/admin/admin.css','/icon.png','/hub.js','/offline.js','/game.webmanifest']:
        assert req('GET',path)[0]==200,path
    subprocess.run([sys.executable,'-B','tests/hub_test.py'],cwd=root,check=True,env={
        **os.environ,'ECHO_TEST_URL':f'http://127.0.0.1:{port}/','ECHO_HUB_STAGING':'1',
        'ECHO_TEST_TAPES':str(tapes),'ECHO_LEGACY_HUB':'0'})
    account=json.loads(req('POST','/api/guest',{})[1])
    auth={'Authorization':'Bearer '+account['token']}
    from gameplay_measurement import exercise as measure
    measure(req,{'Cookie':h['Set-Cookie'].split(';')[0]},account,auth)
    from content_studio import exercise as publish
    # Run Content Studio from its own isolated dashboard client, as in operations_ui.
    publish(req,{'X-Forwarded-For':'192.0.2.33','Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'})
    start=time.perf_counter()
    for level in range(1,11):
        tape=(tapes/f'{level}.tape').read_text()
        response=req('POST','/api/race',{'kind':'campaign','mode':1,'level':level,'tape':tape},auth)
        assert response[0]==200, (level,response[0])
        result=json.loads(response[1])
        golden=expected['runs'][str(level)]
        assert result['points']==golden['points'] and abs(result['ms']/1000-golden['seconds'])<.006, (level,result)
    # Never accept a claimed score, duplicate best, malformed tape or trailing input.
    def submit(t):
        return req('POST','/api/race',{'kind':'campaign','mode':1,'level':10,'tape':t,'points':99999999},auth)
    repeat=submit(tape)
    assert repeat[0]==200 and json.loads(repeat[1])=={**result,'changed':False}
    for bad in ['',tape[:-5],tape+'!',tape+tape]:
        assert 400 <= submit(bad)[0] < 500
    # Compare client receipts with the independent server replay for the new
    # exits, preserving the same player's ten distinct campaign wins.
    if os.environ.get('ECHO_TEST_TAPES'):
        escapes=json.loads((tapes/'escapes.json').read_text())
        assert [run['level'] for run in escapes]==list(range(1,11))
        for run in escapes:
            points,ms=run.pop('points'),run.pop('ms')
            status,body,_=req('POST','/api/race',run,auth)
            assert status==200,(run['level'],status)
            got=json.loads(body)
            assert (got['points'],got['ms'])==(points,ms),(run['level'],got,points,ms)
        assert req('POST','/api/race',{**escapes[0],'version':6},auth)[0]==400
        print('PASS every alternate exit with identical points and milliseconds, stale rules rejected')
    from coins import exercise as coins
    coins(req,{'Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'},account,auth)
    from tournament_lifecycle import exercise as tournament_test
    tournament_test(req,{'Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'},account,auth,docker,app,(tapes/'2.tape').read_text())
    from layout_release import exercise as field_test
    field_test(req,{'Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'},account,auth,docker,app,(root/'game/Assets/Runner/Resources/HeistRoutes.txt').read_text().splitlines()[1])
    from ops_qualification import exercise as qualify
    qualify(req,{'Cookie':h['Set-Cookie'].split(';')[0],'X-Echo-Admin':'1'},account,auth,docker,app,(tapes/'2.tape').read_text())
    # Restore only the ephemeral Linux test database into a separate schema.
    recovery='''set -eu
export MYSQL_PWD="$MARIADB_ROOT_PASSWORD"
mariadb -uroot -e 'CREATE DATABASE rehearsal'
mariadb-dump -uroot --single-transaction echoheist >/tmp/fixture.sql
mariadb -uroot rehearsal </tmp/fixture.sql
for schema in echoheist rehearsal; do
  mariadb -uroot -N "$schema" -e 'SELECT COUNT(*),SUM(points),SUM(ms),BIT_XOR(CRC32(tape)) FROM scores; SELECT COUNT(*) FROM players; SELECT COUNT(*) FROM wins'
done'''
    rows=docker('exec',db,'sh','-ec',recovery).splitlines()
    assert len(rows)==6 and rows[:3]==rows[3:] and rows[0].split()[0]=='20' and rows[2]=='10',rows
    if '--districts' in sys.argv:
        # The 10-vault database restore assertions above stay intact. Continue
        # with vaults 11-50 on that same account, under a separate test peer.
        proof=(root/'game/Assets/Runner/Resources/HeistRoutes.txt').read_text().splitlines()
        scores=json.loads((root/'tests/Runner.Tests/district-scores.json').read_text())
        assert len(scores)==40 and len(proof)==50
        peer={**auth,'X-Forwarded-For':'192.0.2.29'}
        prefs=json.loads(req('GET','/api/privacy',headers=peer)[1])
        assert req('PUT','/api/privacy',{**prefs,'rankings':True},peer)[0] in (200,204)
        for n,points in enumerate(scores,11):
            doc={'kind':'campaign','level':n,'mode':1,'tape':proof[n-1]}
            status,data,_=req('POST','/api/race',doc,peer)
            assert status==200 and json.loads(data)['points']==points,(n,status,data[:80])
            if n%10==0:
                status,data,_=req('GET',f'/api/board?kind=campaign&mode=1&level={n}',headers=peer)
                assert status==200 and any(t['points']==points for t in json.loads(data)),(n,status,data[:100])
        assert req('POST','/api/race',{**doc,'level':51},peer)[0]==400
        profile=json.loads((tapes/'campaign-perfect.json').read_text())
        assert profile['Caches']==profile['Contracts']==2**50-1
        status,_,tag=req('PUT','/api/save',profile,{**peer,'If-Match':'"0"'})
        assert status==204,status
        assert req('PUT','/api/save',profile,{**peer,'If-Match':'"0"'})[0]==409
        for version in (None, *map(str,range(7,release['rules'])), str(release['rules']+1)):
            old={**peer,'X-Echo-Rules':version,'If-Match':tag['ETag']}
            for method,path,packet in [('GET','save',None),('PUT','save',{'Unlocked':1}),
                ('GET','ghost/example',None),('POST','duel/play',{}),('POST','race',doc),
                ('GET','tournaments',None),('GET','board',None),('GET','challenges',None)]:
                code,data,_=req(method,'/api/'+path,packet,old)
                assert code==426 and json.loads(data)=={'code':'update_required','rules':12},(path,code)
        assert req('POST','/api/race',{**doc,'version':7},peer)[0]==400
        print('PASS absent, older and future protocol checks and stale replay rejection')
        status,body,headers=req('GET','/api/save',headers=peer)
        assert status==200 and tag['ETag']==headers['ETag'] and json.loads(body)==profile
        prefs=json.loads(req('GET','/api/privacy',headers=peer)[1])
        assert req('PUT','/api/privacy',{**prefs,'rankings':False},peer)[0] in (200,204)
        print('PASS all 50 campaign scores, four new finale boards, 50-bit cloud save and stale overwrite protection')
    if '--recovery' in sys.argv:
        from rehearsal import exercise as recovery_drill
        recovery_drill(root,db,docker)
    from safeguards import exercise
    exercise(req,h,account,auth,docker,app,key)
    docker('cp',str(root/'hosting/tests/access.mjs'),app+':/app/test-access.mjs')
    print(docker('exec',app,'node','test-access.mjs'),flush=True)
    check_regions()
    print('PASS C# vs WASM score/time parity, rejection, deduplication and isolated database restore')
    print('PASS Linux package, HTTPS proxy checks, admin session, all 10 verified levels in %.2f seconds'%(time.perf_counter()-start))
    print(docker('stats','--no-stream','--format','{{.MemUsage}}',app))
finally:
    for name in [app,db]:docker('stop','-t','2',name,check=False)
    docker('network','rm',net,check=False)
