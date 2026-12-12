"""Exercise virtual currency, retry safety and real entitlement ownership."""
import json
import secrets
from concurrent.futures import ThreadPoolExecutor


def exercise(req,admin,player,auth):
    def body(path,headers):
        s,b,_=req('GET',path,headers=headers)
        assert s==200,(path,s)
        return json.loads(b)
    def post(path,data,headers,status=200):
        s,b,_=req('POST',path,data,headers)
        assert s==status,(path,s,status,b[:80])
        return json.loads(b) if s==200 else None
    wallet='/api/wallet'
    prior=body(wallet,auth)['balance']
    assert prior>=200 and req('GET',wallet)[0]==401
    adjustment={'id':player['id'],'reason':'Staging event compensation','requestId':secrets.token_hex(16),'amount':125}
    with ThreadPoolExecutor(2) as pool:
        credits=list(pool.map(lambda _:post('/admin/data/adjust-wallet',adjustment,admin),range(2)))
    assert all(w['balance']==prior+125 for w in credits)
    seq=credits[0]['receipts'][0]['seq']
    post('/admin/data/adjust-wallet',{**adjustment,'amount':127},admin,409)
    action={'action':'redeem','sku':'junction-runner','price':40}
    post(wallet,{**action,'price':1},auth,409)
    with ThreadPoolExecutor(2) as pool:
        items=list(pool.map(lambda _:post(wallet,action,auth),range(2)))
    assert all(w['balance']==prior+85 and sum(x['equipped'] for x in w['items'])==1 for w in items)
    reversal={**adjustment,'reverse':seq,'reason':'Resolve staging adjustment'}
    assert post('/admin/data/adjust-wallet',reversal,admin)['balance']==prior-40
    assert post('/admin/data/adjust-wallet',reversal,admin)['balance']==prior-40
    desk=body('/admin/data/economy',admin)
    assert sum(int(row['coins']) for row in desk['flow'])==prior-40
    settings={'action':'rules','revision':desk['rules']['revision'],'first':23,'clean':12,'reason':'Staging balance update'}
    post('/admin/data/economy',settings,admin,204)
    post('/admin/data/economy',settings,admin,409)
    catalog={'action':'item','revision':0,'sku':'night-courier','title':'Night Courier','active':True,'price':32,'reason':'New heist reward'}
    post('/admin/data/economy',catalog,admin,204)
    assert any(i['sku']==catalog['sku'] for i in body(wallet,auth)['items'])
    post('/admin/data/economy',{**catalog,'revision':1,'active':False},admin,204)
    assert all(i['sku']!=catalog['sku'] for i in body(wallet,auth)['items'])
    print('PASS verified achievements, concurrent coin grants and redemptions, receipt reversals, catalogue and balance changes')
