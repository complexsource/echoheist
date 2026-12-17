import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
const origin='http://127.0.0.1:18770';
const call=(path,method='GET',body,token='',headers={})=>fetch(origin+'/api/'+path,{method,headers:{'X-Echo-Rules':'12',
  'Content-Type':'application/json',Authorization:'Bearer '+token,...headers},body:JSON.stringify(body)});
const guest=await (await call('guest','POST',{})).json();
let owner=guest.token;
try{
  const profile={Best:Array(30).fill(0),Gear:Array(6).fill(0),Unlocked:2,LegacyRuns:[]};
  const race=(n,fn)=>Promise.all(Array.from({length:n},(_,i)=>fn(i)));
  const saves=await race(8,i=>call('save','PUT',{...profile,Credits:i},owner,{'If-Match':'"0"'}));
  assert.equal(saves.filter(v=>v.status===204).length,1);
  assert.equal(saves.filter(v=>v.status===409).length,7);
  const stored=await call('save','GET',undefined,owner);
  assert.equal(stored.headers.get('etag'),'"1"');
  assert.equal((await stored.json()).Credits,saves.findIndex(v=>v.status===204));
  const checkins=await race(8,async()=> (await call('checkin','POST',{},owner)).json());
  assert(checkins.every(v=>v.streak===1&&v.total===1&&!v.apple&&!v.google));
  const tape=(await readFile('Builds/Link16/1.tape','utf8')).trim();
  const runs=await race(5,async()=> (await call('race','POST',{kind:'campaign',mode:1,level:1,tape,points:999999},owner)).json());
  assert.equal(runs.filter(v=>v.changed).length,1);
  assert(runs.every(r=>r.points===runs[0].points&&r.points!==999999));
  const {code}=await (await call('code','POST',{code:'recovery'},owner)).json();
  const attempts=await race(4,()=>call('redeem','POST',{code}));
  const success=attempts.filter(v=>v.status===200);
  assert.equal(success.length,1);
  const previous=owner;
  owner=(await success[0].json()).token;
  assert.equal((await call('me','GET',undefined,previous)).status,401);
  assert.equal(attempts.filter(v=>v.status===400).length,3);
  assert.equal((await call('me','GET',undefined,owner)).status,200);
  console.log('PASS one save won, seven conflicts, single check-in, single ranked replay and one recovery winner.');
}finally{await call('account','DELETE',undefined,owner)}
