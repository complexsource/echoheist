// Exercise a reviewed, Google-only deployment in a disposable MariaDB instance.
import assert from 'node:assert/strict';
import {randomBytes,createHash} from 'node:crypto';
import http from 'node:http';
const host='staging.echo.invalid',origin='https://'+host;
assert.equal(process.env.ECHO_ORIGIN,origin);
assert.equal(process.env.ECHO_ISOLATED_TEST,'1');
const rand=n=>randomBytes(n).toString('hex').toUpperCase();
const preview=process.argv.includes('--closed');
const operatorKey=rand(32),operatorSeed=rand(20);
Object.assign(process.env,{PORT:'3003',ECHO_ISOLATED_TEST:'0',ECHO_ELIGIBILITY_RELEASE:'profile-v1',
  ECHO_PROFILE_MARKETS:'{"IN":18,"GB":13}',ECHO_SOCIAL_MARKETS:'IN,GB',ECHO_EVENT_MARKETS:'IN,GB',
  ECHO_PROFILE_KEY:rand(32),ECHO_PROFILE_REGISTRATION:'reviewed',ECHO_GOOGLE_PRIVATE_SAVES:'1',
  GOOGLE_CLIENT_ID:'fixture.invalid',GOOGLE_CLIENT_SECRET:rand(32),
  ECHO_OPERATORS:JSON.stringify([{id:'regional-qa',roles:['security'],digest:createHash('sha256').update(operatorKey).digest('hex').toUpperCase(),totpHex:operatorSeed}])});
if(preview)for(const name of ['ECHO_ELIGIBILITY_RELEASE','ECHO_PROFILE_MARKETS','ECHO_SOCIAL_MARKETS','ECHO_EVENT_MARKETS'])delete process.env[name];
const {query,transaction,hash}=await import('./db.mjs');
const {attachGuest}=await import('./registration.mjs');
const {policy,changePolicy}=await import('./launch.mjs');
const settings={accounts:true,social:true,events:true,minimumAge:13,countries:['GB','IN','US']};
async function apply(){return changePolicy({settings,revision:(await policy()).revision,reason:'Isolated policy review'},'regional-qa')}
const {revision}=preview?{revision:26}:await apply();
await import('./server.mjs');
// Synthetic ingress addresses, looked up locally, never contacted.
const ips={IN:'49.36.0.',US:'8.8.8.',CA:'24.48.0.',GB:'86.0.0.',AU:'203.0.178.',unknown:'192.0.2.'};
let ip=50,cookie='',market='GB';
async function call(path,expected,token,body,method=body?'POST':'GET'){
  const result=await new Promise((resolve,reject)=>{
    const req=http.request({hostname:'127.0.0.1',port:3003,path:path.startsWith('/')?path:'/api/'+path,method,headers:{'X-Echo-Rules':'12',
      ...(path.startsWith('/admin/')?{'X-Echo-Admin':'1',Cookie:cookie}:{}),
      Host:host,Origin:origin,'X-Forwarded-Proto':'https','X-Forwarded-For':ips[market]+(ip++%250+1),'CF-IPCountry':'GB',
      'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})}},res=>{
        if(res.headers['set-cookie'])cookie=res.headers['set-cookie'][0].split(';')[0];
        let data='';res.on('data',c=>data+=c);res.on('end',()=>resolve({status:res.statusCode,data}));
      });
    req.on('error',reject);req.end(body?JSON.stringify(body):undefined);
  });
  assert.equal(result.status,expected,path+' '+result.status+' expected '+expected);
  return result.status===200?JSON.parse(result.data):null;
}
const choice={country:'GB',accept:true,revision};
const admin='/admin/data/';
const change=(user,action,revision,expected)=>call(admin+'player-change',expected,null,
  {action,id:user.id,confirmId:user.id,username:user.username,reason:'Closed playtest',revision});
if(preview){
  const {totp}=await import('./operators.mjs');
  const {now}=await import('./db.mjs');
  await call(admin+'player-change',401,null,{action:'enroll'});
  await call(admin+'login',204,null,{key:operatorKey,code:totp(operatorSeed,Math.floor(now()/30))});
  assert.deepEqual((await call('access/status',200)).countries,[]);
}
async function register(age){
  const username='Agent_'+rand(4);
  const guestKey=rand(32);
  const {token,id}=await call('registration/guest',200,null,{guestKey,age,username});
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
  if(preview){
    const user={id,username};
    assert.equal((await call('access/status',200,google)).competitionReview,false);
    await call('access/region',403,google,{...choice,tester:true});
    await call('friends',403,google);
    await change(user,'enroll',0,age<18?422:204);
    if(age<18){
      await call('access/region',403,google,{...choice,age:24});
      await call('account',204,google,null,'DELETE');
      return;
    }
    await change(user,'enroll',0,409);
    const {account}=await call(admin+'player?id='+id,200);
    assert(account.testUntil>0 && !account.canEnroll);
    const status=await call('access/status',200,google);
    assert(status.competitionReview && !status.socialAccess);
    assert.deepEqual(status.countries,['GB']);
    assert.deepEqual(status.floors,[18]);
    await call('access/region',403,google,{...choice,accept:false});
    await call('access/region',403,google,{...choice,country:'NZ'});
    await call('access/region',403,google,{...choice,revision:0});
    for(const country of ['IN','US','CA','AU','GB']){
      market=country;
      const detected=await call('access/status',200,google);
      assert.deepEqual(detected.countries,[country]);
      assert(!detected.profileAccess); // Previous location cannot authorize this one.
      if(country!=='GB')await call('access/region',403,google,choice);
      const grant=await call('access/region',200,google,{...choice,country});
      assert(grant.profileAccess&&grant.socialAccess&&grant.eventAccess);
      assert.equal((await call('access/status',200,google)).profileAccess,true);
    }
    await call('tournaments',403,google);
    await call('privacy',200,google,{revision:0,notice:1,social:true,rankings:true},'PUT');
    await call('tournaments?build=26',200,google);
    await call('board?kind=campaign&level=1&mode=1',200,google);
    return {id,username,token:google};
  }
  const status=await call('access/status',200,google);
  assert.deepEqual(status.countries,['GB']);assert.deepEqual(status.floors,[13]);
  if(age<18){
    market='IN';
    assert((await call('access/status',200,google)).regionRestricted);
    await call('access/region',403,google,choice);
    market='GB';
  }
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
if(preview)await register(17);
const a=await register(preview?18:13),b=await register(29);
market='unknown';
assert((await call('access/status',200,a.token)).regionRestricted);
await call('friends',403,a.token);
await call('access/region',403,a.token,choice);
await call('me',200,a.token);
market='GB';
await call('friend',204,a.token,{id:b.id,action:'request'});
const duel=(who,other,action,room='',expected=200,extra={})=>call('duel',expected,who.token,{id:other.id,action,level:2,count:3,room,...extra});
await duel(a,b,'join','',403);
await call('duel/play',403,a.token,{id:b.id,action:'join',level:2});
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
// Reuse the real level 2 controller recording. Never accept client scores.
const play=(who,action,room='',extra={},status=200)=>call('duel/play',status,who.token,
  {id:who===a?b.id:a.id,action,room,level:2,offset:0,cursor:0,delta:'',...extra});
const record=Buffer.from(tape,'base64'),words=[];
for(let i=0;i<record.length;i+=4){
  for(let j=0;j<record[i];j++)words.push(record[i+1],record[i+2],record[i+3],0);
}
const raw=Buffer.from(words),full=raw.toString('base64');
const mid=4*Math.floor(words.length/8),part=raw.subarray(0,mid).toString('base64');
const rematch=async()=>{
  const first=await play(a,'join');assert(first.waiting);
  await play(b,'join','',{level:1},409);
  const paired=await play(b,'join');assert(paired.delay>0&&!paired.waiting);
  assert.equal(first.room,paired.room);
  return first.room;
};
const age=(room,ms=160000)=>query('UPDATE arena_rooms SET starts=starts-? WHERE room=?',[ms,room]);
const room1=await rematch();
await play(a,'finish',room1,{delta:full},422);
await play(b,'poll',room1,{delta:'bad!'},400);
await age(room1);
await play(a,'finish',room1,{delta:part,points:9999999},422);
await play(a,'poll',room1,{offset:5},409);
await play(b,'poll',room1,{delta:'/////w=='},422);
assert.equal((await play(b,'poll',room1,{delta:part})).ack,mid/4);
assert.equal((await play(b,'poll',room1,{delta:part})).ack,mid/4);
const different=Buffer.from(raw.subarray(0,4));different[2]^=1;
await play(b,'poll',room1,{delta:different.toString('base64')},409);
const received=await play(a,'poll',room1,{delta:part});
assert.equal(received.delta,part);assert.equal(received.ack,mid/4);
const final=await play(a,'finish',room1,{delta:raw.subarray(mid).toString('base64'),offset:mid/4,cursor:mid/4,points:999999});
const won=final.result,lost=(await play(b,'poll',room1)).result;
assert.equal(won.outcome,'win');assert.equal(won.reason,'First escape');assert.equal(won.coins,5);
assert.equal(lost.outcome,'loss');assert.equal(lost.coins,0);assert.equal(lost.id,a.id);
assert.equal(won.points,lost.other);assert.equal(lost.points,won.other);
assert(won.points>0&&won.points<999999&&lost.points>0&&won.crystals>lost.crystals);
assert.equal(won.oppCrystals,lost.crystals);assert.equal(won.ms,lost.ms);
assert.deepEqual(await play(a,'finish',room1,{delta:full}),final);
assert.equal((await query('SELECT * FROM arena_rooms WHERE room=?',[room1])).length,0);
const room2=await rematch();assert.notEqual(room1,room2);
assert.deepEqual((await play(b,'finish',room1,{delta:full})).result,lost);
await age(room2);
await play(b,'poll',room2,{delta:part});
assert.equal((await play(a,'finish',room2,{delta:full})).result.coins,0);
const room3=await rematch();await age(room3,250000);
assert.equal((await play(a,'poll',room3)).result.outcome,'draw');
assert.equal((await play(b,'poll',room3)).result.outcome,'draw');
const room4=await rematch();await age(room4);
assert.equal((await play(a,'leave',room4)).result.outcome,'loss');
assert.equal((await play(b,'poll',room4)).result.reason,'Forfeit');
const room5=await rematch();await age(room5);
await query('UPDATE arena_rooms SET a_seen=IF(a=?,0,a_seen),b_seen=IF(b=?,0,b_seen) WHERE room=?',[b.id,b.id,room5]);
assert.equal((await play(a,'poll',room5)).result.reason,'Disconnect');
const results=await call('duel/history',200,a.token);
assert.equal(results.wins,3);assert.equal(results.losses,1);assert.equal(results.draws,1);
assert.equal(results.rows.length,4);assert(results.more);assert(results.leaders.some(r=>r.id===a.id&&r.wins===3));
assert.equal((await call('duel/history?offset=4',200,b.token)).rows.length,1);
await call('duel/history?offset=-1',400,b.token);
const room6=await rematch();await age(room6);
const both=await Promise.all([play(a,'finish',room6,{delta:full}),play(b,'finish',room6,{delta:full})]);
assert.deepEqual(both.map(x=>x.result.outcome).sort(),['loss','win']);
const waiting=await play(a,'join');
await play(a,'leave',waiting.room);
assert.equal((await query('SELECT 1 FROM arena_matches WHERE room=?',[waiting.room])).length,0);
if(preview){
  const page=await call(admin+'arena?level=2&q='+a.username,200);
  assert.equal(page.stats.games,6);assert.equal(page.scores.length,1);assert.equal(page.scores[0].coins,5);
  assert.equal(page.rows.find(r=>r.room===room1).paid,5);
  assert.equal((await call(admin+'arena?q='+room1,200)).rows.length,1);
  const update={prize:7,revision:page.rules.revision,reason:'Verify arena prize'};
  await call(admin+'arena-prize',422,null,{...update,prize:-1});
  await call(admin+'arena-prize',204,null,update);
  await call(admin+'arena-prize',409,null,update);
  assert.equal((await call('duel/history',200,a.token)).prize,7);
  await call(admin+'arena-prize',204,null,{...update,prize:5,revision:update.revision+1});
}
const timed=await rematch();await age(timed);
await play(a,'join','',{},409);
await play(a,'poll',timed,{delta:part});
await age(timed,100000);
const timeout=(await play(b,'poll',timed)).result;
assert.equal(timeout.reason,'Time limit');assert.equal(timeout.outcome,'loss');
assert.equal((await play(a,'poll',timed)).result.coins,0);
// Alternating direction once a second exhausts all three lives on vault 2.
const eliminated=await rematch();await age(eliminated);
const moves=Buffer.alloc(678*4);
for(let i=0;i<678;i++)moves.writeUInt32LE(Math.floor(i/60)%2?0x7f00:0x7ffe,i*4);
const dnf=(await play(b,'finish',eliminated,{delta:moves.toString('base64')})).result;
assert.equal(dnf.reason,'Out of lives');assert.equal(dnf.outcome,'loss');
const survivor=(await play(a,'poll',eliminated)).result;
assert.equal(survivor.outcome,'win');assert.equal(survivor.coins,0);
const abandoned=await rematch();await age(abandoned);
await query('UPDATE arena_rooms SET a_seen=0,b_seen=0 WHERE room=?',[abandoned]);
await play(a,'poll',abandoned,{},409);
assert.equal((await query('SELECT 1 FROM arena_rooms WHERE room=?',[abandoned])).length,0);
console.log('PASS Arena stream integrity, first escape, two receipts, concurrent finish, rematch, draw, elimination, forfeit, disconnect, stats, standings and daily wallet');

console.log('PASS private live race, shared countdown, replay verification, idempotent finish');
if(preview){
  const revoked=await rematch();
  await change(a,'revoke',1,204);
  assert.equal((await query('SELECT 1 FROM arena_rooms WHERE room=?',[revoked])).length,0);
  assert(!(await call('duel/history',200,b.token)).rows.some(r=>r.id===a.id));
  assert.equal((await call('friends',200,b.token)).rows.length,0);
  await change(a,'enroll',2,204);
  await call('friends',403,a.token);
  await call('access/region',200,a.token,choice);
  await query('UPDATE online_testers SET expires=1 WHERE player=?',[a.id]);
  assert.equal((await call('friends',200,b.token)).rows.length,0);
  const [audit]=await query("SELECT COUNT(*) n FROM player_account_audit WHERE player=? AND reason='Closed playtest'",[a.id]);
  assert.equal(audit.n,3);
  assert.deepEqual((await call('access/status',200)).countries,[]);
}else await apply();
await duel(a,b,'poll',room,403);
await call('duel/history',403,a.token);
await call('friends',403,a.token);
await call('access/region',403,a.token,choice);
assert.equal((await call('access/status',200,a.token)).socialAccess,false);
assert.equal((await call('me',200,a.token)).id,a.id);
await call('account',204,a.token,null,'DELETE');
assert.equal((await query('SELECT rival FROM arena_matches WHERE player=? AND room=?',[b.id,room1]))[0].rival,null);
await call('account',204,b.token,null,'DELETE');
assert.equal((await query('SELECT player FROM arena_matches WHERE room=?',[room1])).length,0);
assert.equal((await query('SELECT 1 FROM online_access WHERE session_hash IN (?,?)',[hash(a.token),hash(b.token)])).length,0);
if(preview){
  assert.equal((await query('SELECT 1 FROM online_testers WHERE player IN (?,?)',[a.id,b.id])).length,0);
  console.log('PASS MFA roster, closed admission in five countries, age floor, expiry, revocation and public isolation');
}
console.log('PASS Google-only admission, declared age, regional floors, default privacy, ranked access, mutual friends, revocation, private saves and erasure');
process.exit(0);
