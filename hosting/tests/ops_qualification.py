"""Exercise support recovery, small concurrent reads and deterministic mission grants."""
import json
import time
from concurrent.futures import ThreadPoolExecutor


def exercise(req,admin,account,auth,docker,app,tape):
    now=int(time.time())
    def post(path,data,headers,expected):
        s,raw,_=req('POST',path,data,headers)
        assert s==expected,(path,s,expected,raw[:100])
    def get(path,headers):
        s,raw,_=req('GET',path,headers=headers)
        assert s==200,(path,s,raw[:80])
        return json.loads(raw)
    item={'id':'echo-return','action':'draft','revision':0,'live':None,'reason':'Regional rehearsal',
          'payload':{'kind':'mission','level':2,'minBuild':24,'platform':'all','start':now-60,'end':now+3600,'days':1,
            'goal':'clear','coins':57,'copy':{'en':{'title':'Junction challenge','body':'Clear Neon Junction.'}}}}
    post('/admin/data/content',item,admin,200)
    post('/admin/data/content',{**item,'action':'publish','revision':1,'target':1},admin,200)
    balance=get('/api/wallet',auth)['balance']
    run={'level':2,'mode':1,'kind':'campaign','tape':tape}
    post('/api/race',run,auth,200);post('/api/race',run,auth,200)
    assert get('/api/wallet',auth)['balance']==balance+57
    assert get('/admin/data/economy',admin)['missions'][0]['players']==1
    post('/admin/data/content',{**item,'revision':1,'live':1,'payload':{**item['payload'],'coins':80}},admin,200)
    post('/admin/data/content',{**item,'revision':2,'live':1,'target':2,'action':'publish'},admin,409)
    post('/admin/data/content',{**item,'revision':2,'live':1,'action':'withdraw'},admin,200)
    # Use a separate ephemeral account for sign-out and preserve baseline fixture identities.
    actor=json.loads(req('POST','/api/guest',{})[1]);pid=actor['id']
    assert len(pid)==16 and all(c in '0123456789ABCDEF' for c in pid)
    action={'id':pid,'reason':'Validate support-assisted sign-out'}
    post('/admin/data/lock-sessions',action,admin,409)
    def sql(code):
        docker('exec',app,'node','--input-type=module','-e',"import {query,pool} from './db.mjs';"+code+";await pool.end()")
    sql(f"""await query("INSERT INTO providers(provider,sub,id) VALUES('Google',REPEAT('F',64),?)",['{pid}'])""")
    post('/admin/data/lock-sessions',action,admin,204)
    assert req('GET','/api/me',headers={'Authorization':'Bearer '+actor['token']})[0]==401
    assert len(get('/admin/data/player?id='+pid,admin)['support'])==1
    audit=get('/admin/data/audit?area=all',admin)
    assert 'economy' in audit['available'] and any(x['area']=='Accounts' and x['subject']==pid for x in audit['rows'])
    for area in audit['available']:
        get('/admin/data/audit?area='+area,admin)
    sql(f"""await query('DELETE FROM players WHERE id=?',['{pid}'])""")
    def read(i):
        began=time.perf_counter()
        path='/api/content?platform=android&locale=en&build=24' if i%2 else '/api/wallet'
        get(path,{**auth,'X-Forwarded-For':'198.51.100.71'})
        return (time.perf_counter()-began)*1000
    with ThreadPoolExecutor(4) as workers:
        durations=sorted(workers.map(read,range(24)))
    print('PASS mission award/freeze, private support revocation, 24 game reads at concurrency 4: median %.1f ms, p95 %.1f ms'%(durations[11],durations[22]))
