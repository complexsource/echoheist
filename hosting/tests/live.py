"""Read-only HTTPS checks. No credentials or player accounts are needed."""
import http.client
import json
import re
import ssl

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

if __name__ == '__main__':
    from origins import verify, live, API
    verify(live)
    headers, data = check('/health')
    assert json.loads(data) == {'game': 'Echo Heist', 'version': '1.0.0', 'rules': 7}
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
    for path in ['/schema.sql', '/server.mjs', '/package.json']:
        # Hostinger may deny these before Express sees the request.
        check(path, (403, 404), 'HEAD')
    print('PASS login required for private endpoints and internal files inaccessible')
