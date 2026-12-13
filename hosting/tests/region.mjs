// Exercise a reviewed, Google-only deployment in a disposable MariaDB instance.
import assert from 'node:assert/strict';
import {randomBytes,createHash} from 'node:crypto';
import http from 'node:http';
const host='staging.echo.invalid',origin='https://'+host;
assert.equal(process.env.ECHO_ORIGIN,origin);
assert.equal(process.env.ECHO_ISOLATED_TEST,'1');
const rand=n=>randomBytes(n).toString('hex').toUpperCase();
Object.assign(process.env,{PORT:'3003',ECHO_ISOLATED_TEST:'0',ECHO_ELIGIBILITY_RELEASE:'profile-v1',
  ECHO_PROFILE_MARKETS:'{"IN":18,"GB":13}',ECHO_SOCIAL_MARKETS:'IN,GB',ECHO_EVENT_MARKETS:'IN,GB',
  ECHO_PROFILE_KEY:rand(32),ECHO_PROFILE_REGISTRATION:'reviewed',ECHO_GOOGLE_PRIVATE_SAVES:'1',
  GOOGLE_CLIENT_ID:'fixture.invalid',GOOGLE_CLIENT_SECRET:rand(32),
  ECHO_OPERATORS:JSON.stringify([{id:'safety',roles:['security'],digest:rand(32),totpHex:rand(20)}])});
const {query,transaction,hash}=await import('./db.mjs');
const {attachGuest}=await import('./registration.mjs');
const {policy,changePolicy}=await import('./launch.mjs');
const settings={accounts:true,social:true,events:true,minimumAge:13,countries:['GB','IN','US']};
async function apply(){return changePolicy({settings,revision:(await policy()).revision,reason:'Isolated policy review'},'safety')}
const {revision}=await apply();
await import('./server.mjs');
let ip=50;
async function call(path,expected,token,body,method=body?'POST':'GET'){
  const result=await new Promise((resolve,reject)=>{
    const req=http.request({hostname:'127.0.0.1',port:3003,path:'/api/'+path,method,headers:{
      Host:host,Origin:origin,'X-Forwarded-Proto':'https','X-Forwarded-For':'192.0.2.'+(ip++),
      'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})}},res=>{
        let data='';res.on('data',c=>data+=c);res.on('end',()=>resolve({status:res.statusCode,data}));
      });
    req.on('error',reject);req.end(body?JSON.stringify(body):undefined);
  });
  assert.equal(result.status,expected,path+' '+result.status+' expected '+expected);
  return result.status===200?JSON.parse(result.data):null;
}
const choice={country:'GB',accept:true,revision};
async function register(age){
  const guestKey=rand(32);
  const {token,id}=await call('registration/guest',200,null,{guestKey,age,username:'Agent_'+rand(4),fullName:'Test Courier'});
  await call('access/region',403,token,choice);
  // Isolated provider identity. Full Google exchange and device binding are tested in access.mjs.
  const google=rand(32);
  await transaction(async q=>{
    await q("INSERT INTO providers(provider,sub,id) VALUES('Google',?,?)",[rand(32),id]);
    await attachGuest(q,id,hash(guestKey),{email:'test@example.invalid',email_verified:true});
    const {now}=await import('./db.mjs');
    await q('INSERT INTO sessions(hash,id,expires) VALUES(?,?,?)',[hash(google),id,now()+7200]);
    await q('INSERT INTO google_save_sessions(session_hash) VALUES(?)',[hash(google)]);
  });
  const status=await call('access/status',200,google);
  assert.deepEqual(status.countries,['GB','IN']);assert.deepEqual(status.floors,[13,18]);
  await call('access/region',403,google,{...choice,accept:false});
  await call('access/region',403,google,{...choice,country:'US'});
  if(age<18)await call('access/region',403,google,{...choice,country:'IN',age:28});
  await call('friends',403,google);
  const approved=await call('access/region',200,google,choice);
  assert(approved.profileAccess&&approved.eventAccess&&approved.socialAccess);
  await call('tournaments',403,google);
  await call('privacy',200,google,{revision:0,notice:1,social:true,rankings:true},'PUT');
  await call('tournaments?build=26',200,google);
  await call('board?kind=campaign&level=1&mode=1',200,google);
  return {token:google,id};
}
const a=await register(13),b=await register(29);
await call('friend',204,a.token,{id:b.id,action:'request'});
const duel=(who,other,action,room='',expected=200,extra={})=>call('duel',expected,who.token,{id:other.id,action,level:2,count:3,room,...extra});
await duel(a,b,'join','',403);
await call('friend',204,b.token,{id:a.id,action:'accept'});
assert.equal((await call('friends',200,a.token)).rows[0].id,b.id);
const {healthDesk}=await import('./health.mjs');
const match=await duel(a,b,'join'),{room}=match;
assert(match.waiting);assert.equal((await healthDesk()).duels.waiting,1);
await duel(b,a,'join','',409,{level:1});
const paired=await duel(b,a,'join');
assert.equal(paired.room,room);assert(paired.delay>0&&!paired.waiting);
await duel(a,b,'poll','stale',409);
const tape=(await import('node:fs')).readFileSync('duel.tape','utf8').trim();
await duel(a,b,'finish',room,422,{tape});
await query('UPDATE friend_duels SET starts=starts-160000 WHERE room=?',[room]);
await duel(a,b,'poll',room);
assert.equal((await duel(b,a,'poll',room)).peer,3);
await duel(a,b,'finish',room,422,{tape:'invalid'});
const finish=await duel(a,b,'finish',room,200,{tape});
assert(finish.mine>0);assert.equal((await duel(a,b,'finish',room,200,{tape})).mine,finish.mine);
assert.equal((await duel(b,a,'finish',room,200,{tape})).theirs,finish.mine);
assert.equal((await healthDesk()).duels.finished,1);
console.log('PASS private live race, shared countdown, replay verification, idempotent finish');
await apply();
await duel(a,b,'poll',room,403);
await call('friends',403,a.token);
await call('access/region',403,a.token,choice);
assert.equal((await call('access/status',200,a.token)).socialAccess,false);
assert.equal((await call('me',200,a.token)).id,a.id);
for(const user of [a,b])await call('account',204,user.token,null,'DELETE');
assert.equal((await query('SELECT 1 FROM online_access WHERE session_hash IN (?,?)',[hash(a.token),hash(b.token)])).length,0);
console.log('PASS Google-only admission, declared age, regional floors, default privacy, ranked access, mutual friends, revocation, private saves and erasure');
process.exit(0);
