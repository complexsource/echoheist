"""Local Docker only. Distinct synthetic actors, one write stream per device."""
import json
import secrets
from concurrent.futures import ThreadPoolExecutor
from math import ceil
from threading import Barrier
from time import perf_counter


def exercise(req, tapes, expected):
    tape = (tapes/'10.tape').read_text().strip()
    profile = json.loads((tapes/'campaign-perfect.json').read_text())
    assert profile['Caches'] == (1 << 50) - 1
    expected_points = expected['runs']['10']['points']
    devices = set()
    for count in (1, 8, 16, 32):
        ready = Barrier(count, timeout=20)

        def device(index):
            headers = {'X-Forwarded-For': f'192.0.2.{40+count+index}'}
            samples = []

            def call(method, path, body=None, expected_status=200, **extra):
                start = perf_counter()
                status, raw, fields = req(method, '/api/'+path, body, {**headers, **extra})
                samples.append((perf_counter()-start)*1000)
                assert status == expected_status, (count, index, path, status)
                return json.loads(raw) if raw else None, fields

            ready.wait()
            player, _ = call('POST', 'guest', {})
            headers['Authorization'] = 'Bearer '+player['token']
            for revision in range(4):
                me, _ = call('GET', 'me')
                assert me['id'] == player['id']
                daily, _ = call('POST', 'checkin', {})
                assert daily['total'] == 1
                credits = 100*index + revision
                call('PUT', 'save', {**profile, 'Credits': credits}, 204, **{'If-Match': f'"{revision}"'})
                current, meta = call('GET', 'save')
                assert meta.get('ETag') == f'"{revision+1}"' and current['Credits'] == credits
                result, _ = call('POST', 'race', {'kind':'campaign', 'mode':1, 'level':10, 'tape':tape})
                assert result['points'] == expected_points and result['changed'] == (revision == 0)
                shared, _ = call('GET', 'blocks')
                assert not shared['rows']
            return player['id'], samples

        start = perf_counter()
        with ThreadPoolExecutor(max_workers=count) as workers:
            reports = list(workers.map(device, range(count)))
        duration = perf_counter()-start
        for key, _ in reports:
            assert key not in devices
            devices.add(key)
        ms = sorted(t for _, sample in reports for t in sample)
        assert len(ms) == count*25
        print('PASS %d clients, %d requests, %.1f requests/s, p50 %.1f ms, p95 %.1f ms, max %.1f ms' %
              (count, len(ms), len(ms)/duration, ms[(len(ms)-1)//2], ms[ceil(.95*len(ms))-1], ms[-1]), flush=True)
        assert req('GET', '/health')[0] == 200

    # Real username registration and returning guest requests take a second
    # route through the session issuer. Race both unique and repeated proofs.
    def register(bodies):
        barrier = Barrier(len(bodies), timeout=20)
        def run(pair):
            index, data = pair
            barrier.wait()
            s, body, _ = req('POST', '/api/registration/guest', data,
                             {'X-Forwarded-For': f'192.0.2.{128+index}'})
            assert s in (200, 409), ('registration', index, s)
            return s, json.loads(body)
        with ThreadPoolExecutor(max_workers=len(bodies)) as workers:
            return list(workers.map(run, enumerate(bodies)))

    def guest(name):
        return {'guestKey':secrets.token_hex(32).upper(), 'age':25, 'username':name}

    bodies = [guest('RunnerQA'+str(i)) for i in range(32)]
    first = register(bodies)
    assert all(s == 200 and v['created'] for s, v in first)
    ids = [v['id'] for _, v in first]
    assert len(set(ids)) == len(ids) and not devices.intersection(ids)
    second = register(bodies)
    assert all(s == 200 and not v['created'] for s, v in second)
    assert ids == [v['id'] for _, v in second]
    concurrent = register([guest('OneRunner')]*8)
    assert all(s == 200 for s, _ in concurrent)
    assert len({v['id'] for _, v in concurrent}) == 1 and sum(v['created'] for _, v in concurrent) == 1
    conflict = register([guest('OnlyOne') for _ in range(8)])
    assert sorted(s for s, _ in conflict) == [200]+[409]*7
    assert all(v.get('error') == 'username_taken' for s, v in conflict if s == 409)
    print('PASS 32 parallel registered guests and returning IDs, concurrent retry and username collision', flush=True)
