"""Read-only HTTPS checks. No credentials or player accounts are needed."""
import http.client
import json
import re
import ssl
import hashlib
from pathlib import Path
import sys
import time
import zipfile

HOST = 'echoheist.cxsource.tech'

def check(path, status=200, method='GET'):
    connection = http.client.HTTPSConnection(HOST, timeout=30, context=ssl.create_default_context())
    try:
        connection.request(method, path, headers={'Cache-Control': 'no-cache'})
        response = connection.getresponse()
        accepted = status if isinstance(status, tuple) else (status,)
        assert response.status in accepted, (path, response.status)
        data = response.read()
        return response.headers, data
    finally:
        connection.close()

def deployment(wait_seconds):
    """Compare the installed app and game with this checkout, not just the marketing version."""
    from origins import API, live
    base=Path(__file__).resolve().parents[1]
    def digest(parts):
        h=hashlib.sha256()
        for data in parts:
            # Match Node's readFile(..., 'utf8') before normalizing line endings.
            h.update(data.decode('utf8',errors='replace').replace('\r\n','\n').encode('utf8')+b'\0')
        return h.hexdigest()[:20]
    with zipfile.ZipFile(base/'release/player.zip') as pack:
        index=pack.read('web/index.html')
    files=json.loads((base/'runtime-files.json').read_text())
    expected={'version':'1.0.0','rules':12,'player':digest([index]),
              'server':digest((base/name).read_bytes() for name in files)}
    deadline=time.monotonic()+wait_seconds
    while True:
        try:
            for host in (HOST,API):
                status,body,headers=live(host,'GET','/release.json',{})
                assert status==200 and 'no-store' in headers.get('Cache-Control',''),(host,status)
                assert json.loads(body)==expected,host
            print('PASS both hostnames match the release',expected,flush=True)
            break
        except (AssertionError,ValueError,OSError,http.client.HTTPException) as error:
            if time.monotonic()>=deadline:
                raise RuntimeError('Expected release not confirmed on '+host) from error
            print('Waiting for rollout on',host,flush=True)
            time.sleep(15)
    assert check('/')[1].replace(b'\r\n',b'\n')==index.replace(b'</body>',b"<script src='/hub.js'></script><a class='geo-credit' href='https://db-ip.com/' rel='noreferrer'>IP Geolocation by DB-IP</a></body>").replace(b'\r\n',b'\n')
    with zipfile.ZipFile(base/'release/player.zip') as pack:
        shell=re.findall(rb'runner\.(?:js|css)\?v=[0-9.]+',index)
        assert len(shell)==2 and shell[0].split(b'=')[1]==shell[1].split(b'=')[1]
        for asset in shell:
            path=asset.decode()
            data=check('/'+path)[1].replace(b'\r\n',b'\n')
            assert data==pack.read('web/'+path.split('?')[0]).replace(b'\r\n',b'\n'),path
    print('PASS live HTML and versioned controls match the packaged player',flush=True)


if __name__ == '__main__':
    from origins import verify, live, API
    if '--match-release' in sys.argv:
        deployment(1200 if '--wait' in sys.argv else 0)
    verify(live)
    headers, data = check('/health')
    assert json.loads(data) == {'game': 'Echo Heist', 'version': '1.0.0', 'rules': 12}
    print('PASS trusted HTTPS and live database connection')
    _, home = check('/')
    assert b"src='/hub.js'" in home and b'echoPlayer.boot' in home
    assets = set(re.findall(rb"Build/[0-9a-f]{32}\.(?:loader\.js|(?:data|wasm|framework\.js)\.unityweb)", home))
    assert len(assets) == 4
    for asset in assets:
        headers, _ = check('/' + asset.decode(), method='HEAD')
        assert int(headers.get('Content-Length', 1)) > 0
    for path in ['/icon.png', '/favicon.ico', '/hub.js', '/offline.js', '/game.webmanifest', '/admin/', '/admin/admin.js', '/admin/admin.css']:
        assert check(path)[1], path
    print('PASS web player, game assets, offline support and dashboard shell')
    for page in ['/delete-account/','/delete-account/withdraw']:
        headers,body=check(page)
        assert b'<form' in body and 'no-store' in headers.get('Cache-Control','')
    for page in ['/privacy','/terms','/cookies','/community','/support']:
        headers,body=check(page)
        assert b'CXSOURCE' in body and b'echoheist@cxsource.tech' in body and 'no-store' in headers.get('Cache-Control','')
    print('PASS player policies, support, account deletion and withdrawal')
    status,body,headers=live(API,'GET','/api/access/status',{'Origin':'https://'+HOST})
    assert status==200 and 'no-store' in headers.get('Cache-Control','')
    settings=json.loads(body)
    assert all(settings[k] is False for k in ('accountAccess','active','socialAccess','eventAccess')),settings
    assert not settings['countries']
    print('PASS private guest rollout, public accounts, sharing and events paused')
    headers,body=check('/admin/data/login')
    assert json.loads(body)=={'mfaRequired':True} and 'no-store' in headers.get('Cache-Control','')
    print('PASS live administrator sign-in requires MFA')
    headers,_=check('/api/me',403)
    assert 'no-store' in headers.get('Cache-Control','')
    for path in ['/admin/data/overview', '/admin/data/players']:
        headers, _ = check(path, 401)
        assert 'no-store' in headers.get('Cache-Control', ''), path
    for path in ['/schema.sql', '/server.mjs', '/package.json', '/release/country.mmdb.gz']:
        # Hostinger may deny these before Express sees the request.
        check(path, (403, 404), 'HEAD')
    print('PASS login required for private endpoints and internal files inaccessible')
