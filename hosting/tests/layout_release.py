"""Exercise the shared .NET layout, preview and replay verifier through its real routes."""
import json
import time


def exercise(req,admin,account,auth,docker,app,tape):
    def post(url,body,expected=200,actor=None):
        s,b,_=req('POST',url,body,admin if actor is None else actor)
        assert s==expected,(url,s,expected,b[:90])
        return json.loads(b) if s==200 else None
    url='/admin/data/layout'
    view=post(url,{'level':2,'trace':True})
    assert view['run']['points']>0 and len(view['run']['positions'])>20
    x=view['map']['crystals'][0]['x']
    change={'edits':[{'kind':'crystal','index':0,'x':x+1}]}
    changed=post(url,{'level':2,'layout':change,'trace':True})
    assert changed['map']['crystals'][0]['x']==x+1 and changed['run']
    post(url,{'level':2,'layout':{'edits':[{'kind':'ladder','index':999,'x':100}]}},422)
    now=int(time.time())
    doc={'kind':'practice','level':2,'platform':'all','minBuild':24,'start':now-20,'end':now+1800,'layout':change,
         'copy':{'en':{'title':'Junction field course','body':'Follow the upper path through the junction.'}}}
    item={'id':'junction-course','reason':'Verified field route','revision':0,'live':None,'action':'draft','payload':doc}
    post('/admin/data/content',{**item,'payload':{**doc,'proof':'invalid'}})
    post('/admin/data/content',{**item,'revision':1,'action':'publish','target':1},422)
    post('/admin/data/content',{**item,'revision':1})
    post('/admin/data/content',{**item,'revision':2,'action':'publish','target':2})
    cup={'id':'pinned-trial','title':'Pinned trial','reason':'Test revision pinning','action':'draft','revision':0,
         'starts':now-20,'ends':now+900,'level':2,'mode':1,'coins':50,'variant':item['id'],'layoutRevision':2}
    post('/admin/data/tournaments',cup,204)
    post('/admin/data/tournaments',{**cup,'revision':1,'action':'publish'},204)
    post('/admin/data/content',{**item,'revision':2,'live':2,'action':'withdraw'})
    course={'format':1,'start':210,'gate':1340,'theme':1,'dashMs':950,'echoMs':4800,'edits':[],
            'rows':[{'left':126 if i else 0,'right':1546 if i else 1672,'ladder':(1290 if i%2 else 310) if i else 0,
                     'crystal':620 if i%2 else 950,'hazard':0,'guard':0,'surface':0} for i in range(3)]}
    for n in (2,3,4,5):
        rows=(course['rows']+[course['rows'][1],course['rows'][2]])[:n]
        result=post(url,{'level':2,'layout':{**course,'rows':rows},'trace':True})
        assert result['run'] and result['run']['points']>0 and len(result['map']['decks'])==n+1, (n,result)
    for bad in ({'start':-10},{'dashMs':0},{'format':2},{'rows':course['rows'][:1]},
                {'rows':[course['rows'][0],{**course['rows'][1],'ladder':1}]}):
        post(url,{'level':2,'layout':{**course,**bad}},422)
    release={**item,'id':'roof-run','payload':{**doc,'layout':course}}
    post('/admin/data/content',release,422)
    release['payload']['minBuild']=26
    costume={**item,'id':'violet-runner','payload':{**doc,'layout':None,'kind':'outfit','level':0,'minBuild':26,
             'suit':3,'armor':5,'visor':1,'trail':4,'projection':2,'emote':3}}
    post('/admin/data/content',{**costume,'payload':{**costume['payload'],'visor':5}},422)
    for entry in (release,costume):
        post('/admin/data/content',entry)
        post('/admin/data/content',{**entry,'revision':1,'action':'publish','target':1})
    def feed(build):
        return {d['id']:d for d in json.loads(req('GET','/api/content?platform=ios&build='+str(build))[1])['items']}
    assert 'roof-run' not in feed(25) and 'violet-runner' not in feed(25)
    assert feed(26)['roof-run']['layout']==course and feed(26)['violet-runner']['emote']==3
    for entry in (release,costume):
        post('/admin/data/content',{**entry,'revision':1,'live':1,'action':'withdraw'})
    print('PASS independent course generation, verified routes, skin availability and old build isolation')
    pid=account['id']
    assert len(pid)==16 and all(c in '0123456789ABCDEF' for c in pid)
    def sql(code):
        docker('exec',app,'node','--input-type=module','-e',"import {query,pool} from './db.mjs';"+code+";await pool.end()")
    sql(f"""await query("INSERT INTO providers(provider,sub,id) VALUES('Google',REPEAT('E',64),?)",['{pid}']);
    await query("INSERT INTO player_sharing(id,notice,rankings,social,revision) VALUES(?,1,1,0,1)",['{pid}'])""")
    post('/api/tournaments',{'id':cup['id'],'action':'enter'},204,auth)
    submit={'id':cup['id'],'revision':2,'tape':tape}
    post('/api/tournaments/run',{**submit,'revision':1},409,auth)
    post('/api/tournaments/run',{**submit,'tape':''},400,auth)
    result=post('/api/tournaments/run',submit,200,auth)
    status,b,_=req('GET','/admin/data/recording?id=pinned-trial&player='+pid,headers=admin)
    rec=json.loads(b)
    assert status==200 and result['points']==rec['run']['points']==rec['points'] and rec['run']['ms']==rec['ms']
    assert rec['map']['crystals'][0]['x']==x+1
    post('/admin/data/tournaments',{**cup,'action':'cancel','revision':2},204)
    sql(f"""await query('DELETE FROM player_sharing WHERE id=?',['{pid}']);await query("DELETE FROM providers WHERE id=? AND provider='Google'",['{pid}'])""")
    health=json.loads(req('GET','/admin/data/service-health',headers=admin)[1])
    assert any(r['area']=='replays' and int(r['requests'])>0 for r in health['rows'])
    print('PASS geometry validation, proof requirement, independently pinned tournament, timed replay and service metrics')
