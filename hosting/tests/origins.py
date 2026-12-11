"""Read-only game, API, CORS and migration checks for staging or production."""
import http.client
import json

GAME = 'echoheist.cxsource.tech'
API = 'apiechoheist.cxsource.tech'
PREVIOUS = 'play.cxsource.tech'


def verify(request):
    site = 'https://' + GAME
    caller = {'Origin': site}
    status, data, _ = request(GAME, 'GET', '/health', {})
    assert status == 200 and json.loads(data)['game'] == 'Echo Heist'
    for host in (PREVIOUS, API):
        status, body, _ = request(host, 'GET', '/health', {})
        assert status == 200 and json.loads(body) == json.loads(data), (host, status)
    preflight = {**caller, 'Access-Control-Request-Method':'PUT',
                 'Access-Control-Request-Headers':'authorization, content-type, if-match, x-unity-version'}
    status, _, h = request(API, 'OPTIONS', '/api/save', preflight)
    assert status == 204 and h.get('Access-Control-Allow-Origin') == site, status
    assert 'PUT' in h['Access-Control-Allow-Methods'] and 'if-match' in h['Access-Control-Allow-Headers'].lower()
    assert 'Origin' in h.get('Vary','') and 'Access-Control-Allow-Credentials' not in h
    status, _, h = request(API, 'GET', '/api/me', caller)
    assert status in (401,403) and h.get('Access-Control-Allow-Origin') == site
    assert 'etag' in h.get('Access-Control-Expose-Headers','').lower()
    assert 'no-store' in h.get('Cache-Control','')
    for change in ({'Origin':'https://unrelated.invalid'}, {'Access-Control-Request-Method':'TRACE'},
                   {'Access-Control-Request-Headers':'x-echo-admin'}):
        status, _, _ = request(API, 'OPTIONS', '/api/save', {**preflight, **change})
        assert status == 403, (change,status)
    for path in ('/admin/', '/admin/data/overview', '/index.html', '/'):
        status, _, h = request(API, 'GET', path, {})
        assert status == 404 and 'Access-Control-Allow-Origin' not in h, (path,status)
    assert request(GAME, 'GET', '/admin/data/overview', {'Origin':'https://'+API})[0] == 403
    print('PASS game, API, legacy continuity, restricted CORS, private response and admin separation')


def live(host, method, path, headers):
    conn = http.client.HTTPSConnection(host,timeout=25)
    try:
        conn.request(method,path,headers={'Cache-Control':'no-cache', **headers})
        reply = conn.getresponse()
        return reply.status, reply.read(), reply.headers
    finally:
        conn.close()


if __name__ == '__main__':
    verify(live)
