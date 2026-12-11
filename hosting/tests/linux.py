"""Install the exact deployment ZIP in temporary, isolated containers. No Hostinger access required."""
import hashlib,http.client,json,os,secrets,subprocess,sys,time
from pathlib import Path
root=Path(__file__).resolve().parents[2]
pkg=root/'Builds/Hosting17/EchoHeist-Hostinger.zip'
repo='--repo' in sys.argv
if repo:
    pkg=pkg.with_name('Git-checkout.zip')
    subprocess.run(['git','archive','--format=zip','--output',str(pkg),'HEAD:hosting'],cwd=root,check=True)
origin='https://echoheist.cxsource.tech'
suffix=secrets.token_hex(4)
net='echo-test-'+suffix
db='echo-db-'+suffix
app='echo-app-'+suffix
key=secrets.token_urlsafe(32)
pwd=secrets.token_hex(32)
env={**os.environ,'MARIADB_PASSWORD':pwd,'DB_PASSWORD':pwd,'ADMIN_KEY_HASH':hashlib.sha256(key.encode()).hexdigest().upper()}
def docker(*args,check=True):
    p=subprocess.run(['docker',*args],env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)
    if check and p.returncode:raise RuntimeError('Docker '+args[0]+' failed. '+p.stdout[-400:].replace(pwd,'[redacted]'))
    return p.stdout.strip()
def req(method,path,body=None,headers=None):
    c=http.client.HTTPConnection('127.0.0.1',18772,timeout=10)
    h={'Host':'echoheist.cxsource.tech','Origin':origin,'X-Forwarded-Proto':'https','X-Forwarded-For':'192.0.2.15','Content-Type':'application/json',**(headers or {})}
    c.request(method,path,json.dumps(body) if body is not None else None,h)
    r=c.getresponse()
    result=r.status,r.read(),r.headers
    c.close()
    return result
docker('network','create',net)
try:
    docker('run','--rm','--network',net,'--name',db,'-e','MARIADB_RANDOM_ROOT_PASSWORD=1','-e','MARIADB_USER=echo','-e','MARIADB_DATABASE=echoheist','-e','MARIADB_PASSWORD','-d','mariadb:11.4')
    docker('run','--rm','--network',net,'--name',app,'-p','127.0.0.1:18772:3000','--cpus=1','--memory=1g',
      '-e','DB_HOST='+db,'-e','DB_NAME=echoheist','-e','DB_USER=echo','-e','DB_PASSWORD','-e','ADMIN_KEY_HASH',
      '-e','NODE_ENV=production','-e','ECHO_ORIGIN='+origin,'-w','/app','-d','node:24-bookworm','sleep','900')
    docker('cp',str(pkg),app+':/tmp/echo.zip')
    install='unzip -q /tmp/echo.zip && npm ci --omit=dev --no-fund --ignore-scripts --fetch-retries=2 && node --version'
    print(docker('exec',app,'sh','-ec',install+(' && npm run build' if repo else ''))[-260:],flush=True)
    for i in range(60):
        if docker('exec',db,'sh','-c','healthcheck.sh --connect --innodb_initialized >/dev/null && echo READY',check=False)=='READY':break
        time.sleep(1)
    docker('exec','-d',app,'sh','-c',"""node -e "require('./server.js')" >/tmp/start.log 2>&1""")
    for i in range(80):
        try:
            if req('GET','/health')[0]==200:break
        except OSError:pass
        time.sleep(1)
    else:raise RuntimeError(docker('exec',app,'tail','-c','450','/tmp/start.log').replace(pwd,'[redacted]'))
    from origins import verify
    verify(lambda host, method, path, headers: req(method, path, headers={'Host':host, 'Origin':'https://'+host, **headers}))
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
    assert req('GET','/admin/data/overview',headers={'Cookie':h['Set-Cookie'].split(';')[0]})[0]==200
    home=req('GET','/')[1]
    assert b"src='/hub.js'" in home
    for path in ['/admin/','/admin/admin.js','/admin/admin.css','/icon.png','/hub.js','/offline.js','/game.webmanifest']:
        assert req('GET',path)[0]==200,path
    account=json.loads(req('POST','/api/guest',{})[1])
    auth={'Authorization':'Bearer '+account['token']}
    start=time.perf_counter()
    for level in range(1,11):
        tape=(root/('Builds/Link16/%d.tape'%level)).read_text()
        response=req('POST','/api/race',{'kind':'campaign','mode':1,'level':level,'tape':tape},auth)
        assert response[0]==200 and json.loads(response[1])['points']>0
    print('PASS Linux package, HTTPS proxy checks, admin session, all 10 verified levels in %.2f seconds'%(time.perf_counter()-start))
    print(docker('stats','--no-stream','--format','{{.MemUsage}}',app))
finally:
    for name in [app,db]:docker('stop','-t','2',name,check=False)
    docker('network','rm',net,check=False)
