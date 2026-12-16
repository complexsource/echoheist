"""Publish and withdraw actual revisions in the disposable database."""
import json
import time


def exercise(req,admin):
    route='/admin/data/content'
    now=int(time.time())
    doc=dict(kind='practice',level=2,start=now-60,end=now+1200,platform='all',minBuild=24,
             copy={'en':{'title':'Neon route','body':'Practice the second ladder.'},'fr':{'title':'Route neon','body':'Prenez la seconde echelle.'}})
    def action(act,rev,live,status=200,**kwargs):
        args=dict(id='neon-practice',reason='Staging content review',action=act,revision=rev,live=live)
        args.update(kwargs)
        got,data,_=req('POST',route,args,admin)
        assert got==status,(act,status,got,data[:80])
        return json.loads(data) if got==200 else None
    def feed(build=24,locale='en'):
        status,raw,_=req('GET',f'/api/content?platform=ios&locale={locale}&build={build}')
        assert status==200
        return json.loads(raw)['items']
    assert req('GET',route)[0]==401
    action('draft',0,None,payload=doc)
    assert not feed()
    action('publish',1,None,target=1)
    assert not feed(23) and feed(locale='fr-CA')[0]['title']=='Route neon'
    assert feed(locale='hi')[0]['body']==doc['copy']['en']['body']
    revised={**doc,'copy':{'en':{'title':'Upper route','body':'Use the upper deck.'}}}
    action('draft',1,1,payload=revised)
    assert feed()[0]['revision']==1
    action('draft',1,1,409,payload=doc)
    action('publish',2,1,target=2)
    action('publish',2,2,target=1)
    action('draft',0,None,id='second-practice',payload=doc)
    action('publish',1,None,409,id='second-practice',target=1)
    action('withdraw',2,1)
    assert not feed()
    data=json.loads(req('GET',route+'?id=neon-practice',headers=admin)[1])
    assert len(data['changes'])==6 and len(data['history'])==2
    action('draft',2,None,422,payload={**doc,'level':11})
    final={**doc,'kind':'mission','level':50,'minBuild':29,'goal':'clean','days':1,'coins':50,
           'copy':{'en':{'title':'The Last Sunrise','body':'Finish Starfall Keep with no damage.'}}}
    for invalid in ({'level':51},{'minBuild':28},{'kind':'practice','layout':{'edits':[]}}):
        action('draft',0,None,422,id='starfall-mission',payload={**final,**invalid})
    action('draft',0,None,id='starfall-mission',payload=final)
    action('publish',1,None,id='starfall-mission',target=1)
    assert not feed(28)
    assert any(x['level']==50 and x['kind']=='mission' for x in feed(29))
    action('withdraw',1,1,id='starfall-mission')
    assert not feed(29)
    print('PASS Starfall mission publication, build 28 exclusion and level boundaries')
    print('PASS content draft, version locks, publish, locale fallback, audience, conflicts, rollback and withdrawal')
