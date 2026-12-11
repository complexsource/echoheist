"""Small repeatable contention checks against the disposable staging stack."""
from concurrent.futures import ThreadPoolExecutor
import json
from math import ceil
from threading import Barrier
from time import perf_counter


def exercise(req):
    def call(method, path, data=None, actor=None, expected=200):
        status, body, _ = req(method, '/api/' + path, data, actor)
        assert status == expected, (path, expected, status)
        if body and status == 200:
            return json.loads(body)

    def header(account):
        return {'Authorization': 'Bearer ' + account['token']}

    players = [call('POST', 'guest', {}) for _ in range(8)]
    owner = header(players[0])
    profile = {'Best': [0]*30, 'Gear': [0]*6, 'Unlocked': 2, 'LegacyRuns': [],
               'LegacyRoutes': [], 'LegacyMillis': []}
    with ThreadPoolExecutor(max_workers=len(players)) as workers:
        def simultaneous(n, fn):
            barrier = Barrier(n, timeout=10)
            def run(i):
                barrier.wait()
                return fn(i)
            return list(workers.map(run, range(n)))

        # Only one of two edits to the same base revision may win.
        writes = simultaneous(2, lambda i: req('PUT', '/api/save', {**profile, 'Credits': 15+i},
                                               {**owner,'If-Match':'"0"'})[0])
        assert sorted(writes) == [204, 409], writes
        assert call('GET', 'save', actor=owner)['Credits'] == 15 + writes.index(204)
        prefs = call('GET', 'privacy', actor=owner)
        edits = simultaneous(2, lambda i: req('PUT', '/api/privacy',
                             {**prefs, 'social': i == 0, 'rankings': i == 1}, owner)[0])
        assert sorted(edits) == [200, 409], edits
        current = call('GET', 'privacy', actor=owner)
        assert current['revision'] == 1 and current['rankings'] == (edits[1] == 200)
        code = call('POST', 'code', {'code': 'device'}, owner)['code']
        links = simultaneous(2, lambda _: req('POST', '/api/redeem', {'code':code})[0])
        assert sorted(links) == [200, 400], links
        assert call('DELETE', 'sessions/others', actor=owner)['removed'] == 1
        rewards = simultaneous(4, lambda _: call('POST','checkin',{},owner))
        assert all(account['total'] == 1 for account in rewards)
        print('PASS simultaneous save, sharing choice, one-time linking and daily check-in', flush=True)

        for person in players[1:]:
            call('POST', 'block', {'id':person['id'], 'blocked':True}, owner, 204)
        first = call('GET', 'blocks?page=0', actor=owner)
        second = call('GET', 'blocks?page=1', actor=owner)
        assert first['more'] and not second['more'] and len(first['rows']) == 4 and len(second['rows']) == 3
        assert {row['id'] for row in first['rows']+second['rows']} == {p['id'] for p in players[1:]}
        print('PASS private, stable pagination for seven blocks', flush=True)

        def read_group(index):
            actor = header(players[index])
            latencies = []
            for _ in range(4):
                for path in ('me', 'privacy', 'friends', 'blocks'):
                    start = perf_counter()
                    data = call('GET', path, actor=actor)
                    latencies.append((perf_counter()-start)*1000)
                    if path == 'me':
                        assert data['id'] == players[index]['id']
                    if path == 'blocks':
                        assert len(data['rows']) == (0 if index else 4)
            return latencies

        times = sorted(ms for batch in simultaneous(len(players), read_group) for ms in batch)
        p95 = times[ceil(.95*len(times))-1]
        print('Loopback with 8 clients and %d reads. p50 %.1f ms, p95 %.1f ms, max %.1f ms' %
              (len(times), times[len(times)//2-1], p95, times[-1]), flush=True)
        assert p95 < 400, 'Local read target missed. Check host load and database latency.'
