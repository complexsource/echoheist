"""Exercise a real stream through Express and MariaDB in the disposable environment."""
import json
import secrets
import time
from datetime import datetime, timezone, timedelta


def exercise(req, admin, player, auth):
    endpoint='/api/measurement'
    stream=secrets.token_hex(32)
    run=secrets.token_hex(16)
    at=int(time.time())
    base={'run':run,'kind':'run_start','platform':'ios','activity':'campaign',
          'level':2,'mode':1,'build':24,'zone':0}

    def event(kind,when):
        return {**base,'kind':kind,'at':when,'id':secrets.token_hex(16)}

    def send(entries, actor=None, **fields):
        return req('POST',endpoint,{'stream':stream,'consent':1,'events':entries,**fields},actor)[0]

    def report(suffix=''):
        status,data,_=req('GET','/admin/data/analytics'+suffix,headers=admin)
        assert status==200,(suffix,status,data[:160])
        return json.loads(data)

    first=(at//86400-3)*86400+60
    entries=[event('run_start',first),event('hit',first+2),event('clear',first+8),event('run_start',first+86400)]
    assert send(entries,consent=0)==400
    assert send([{**entries[0],'email':'sample@example.invalid'}])==422
    assert send(entries)==204
    assert send(entries,auth)==204
    assert send(entries)==403
    assert send(entries,auth)==204
    assert req('GET','/admin/data/analytics')[0]==401
    assert req('GET','/admin/data/analytics?from=2025-02-30',headers=admin)[0]==400
    data=report('?platform=ios&level=2&mode=1&build=24')
    assert {row['kind']:int(row['hits']) for row in data['totals']}=={'run_start':2,'hit':1,'clear':1}
    assert all(int(row['people'])==1 for row in data['totals'])
    assert int(data['retention'][0]['eligible'])==int(data['retention'][0]['returned'])==1
    assert int(data['retention'][1]['eligible'])==0
    assert len(data['zones'])==1 and int(data['zones'][0]['hits'])==1
    assert len(data['days'])==2 and not report('?platform=android')['totals']
    today=datetime.now(timezone.utc).date()
    previous=report('?from='+str(today-timedelta(days=1))+'&to='+str(today))
    assert not previous['totals'] and sum(int(x['hits']) for x in previous['previous'])==4
    details='/admin/data/player?id='+player['id']
    status,raw,_=req('GET',details,headers=admin)
    assert status==200 and len(json.loads(raw)['history'])==4
    assert 'email' not in json.loads(raw)['player']
    fresh=[{**event(kind,at-30+i),'build':35,'level':40,'zone':71} for i,kind in enumerate(
        ['room_enter','first_power','balcony','relic','room_exit'])]
    assert send([{**fresh[0],'zone':72}],auth)==422
    assert send(fresh,auth)==204 and send(fresh,auth)==204
    passage=report('?build=35&level=40')['zones'][0]
    assert int(passage['zone'])==71 and all(int(passage[k])==1 for k in ('entries','finishes','shortcuts','relics','activations'))

    assert req('DELETE',endpoint,{'stream':stream})[0]==204
    assert send(entries,auth)==410 and not report()['totals']
    stream=secrets.token_hex(32)
    performance={**event('performance',at),'frames':600,'elapsedMs':20000,'lateFrames':6,'target':30}
    assert send([performance],auth)==204 and send([performance],auth)==204
    timing=report()['performance']
    assert len(timing)==1 and float(timing[0]['fps'])==30 and float(timing[0]['late'])==1 and int(timing[0]['samples'])==1
    assert req('DELETE',endpoint,{'stream':stream})[0]==204 and not report()['performance']
    assert not json.loads(req('GET',details,headers=admin)[1])['history']
    print('PASS gameplay opt-in, deduplication, linking, filters, cohorts, private timeline and erasure')
