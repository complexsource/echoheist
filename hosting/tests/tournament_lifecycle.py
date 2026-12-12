"""Run an isolated tournament with a server-verified winning replay and a real prize."""
import json
import time


def exercise(req,admin,player,auth,docker,app,tape):
    def sql(code):
        docker('exec',app,'node','--input-type=module','-e',
               "import {query,pool} from './db.mjs';"+code+";await pool.end()")
    def post(url,body,headers,expected):
        s,raw,_=req('POST',url,body,headers)
        assert s==expected,(url,s,expected,raw[:100])
    now=int(time.time())
    url='/admin/data/tournaments'
    args={'id':'junction-trial','title':'Junction Trial','starts':now-120,'ends':now+300,'level':2,'mode':1,'coins':90,'reason':'Staging tournament'}
    def act(action,revision,status=204,**extra):
        post(url,{**args,'action':action,'revision':revision,**extra},admin,status)
    act('draft',0)
    act('publish',1)
    act('settle',2,409)
    event='/api/tournaments'
    post(event,{'action':'enter','id':args['id']},auth,403)
    # Establish an isolated eligible participant without contacting a provider.
    pid=player['id']
    assert len(pid)==16 and all(c in '0123456789ABCDEF' for c in pid)
    sql(f"""await query("INSERT INTO providers(provider,sub,id) VALUES('Google',REPEAT('D',64),?)",['{pid}']);
    await query("INSERT INTO player_sharing(id,notice,rankings,social,revision) VALUES(?,1,1,0,1) ON DUPLICATE KEY UPDATE rankings=1,notice=1",['{pid}'])""")
    post(event,{'action':'enter','id':args['id']},auth,204)
    post(event,{'action':'enter','id':args['id']},auth,204)
    post('/api/race',{'kind':'campaign','level':2,'mode':1,'tape':tape},auth,200)
    board=json.loads(req('GET',event+'?id=junction-trial',headers=auth)[1])
    assert board['standings'][0]['player']==pid and board['standings'][0]['points']>0
    post(event,{'action':'appeal','id':args['id'],'message':'Please review this run'},auth,204)
    sql("await query(\"UPDATE tournaments SET starts=starts-90000,ends=ends-90000 WHERE id='junction-trial'\")")
    act('settle',2,409)
    act('review',2,player=pid,exclude=False)
    prev=json.loads(req('GET','/api/wallet',headers=auth)[1])['balance']
    act('settle',3)
    act('settle',4,409)
    wallet=json.loads(req('GET','/api/wallet',headers=auth)[1])
    assert wallet['balance']==prev+90
    final=json.loads(req('GET',event+'?id=junction-trial',headers=auth)[1])
    assert final['standings'][0]['place']==1 and final['events'][0]['status']=='final'
    # Restore sharing and the synthetic provider before the independent baseline suite.
    sql(f"""await query('DELETE FROM player_sharing WHERE id=?',['{pid}']);
      await query("DELETE FROM providers WHERE provider='Google' AND id=?",['{pid}'])""")
    act('draft',0,id='cancelled-trial')
    act('cancel',1,id='cancelled-trial')
    print('PASS tournament eligibility, enrollment, verified result, appeal, settlement, prize retry and cancellation')
