// Only a reviewed external verifier can sign an admission. Never trust a client age or IP.
import {createPublicKey} from 'node:crypto';
import {jwtVerify} from 'jose';
import {staff} from './operators.mjs';
import {setSharing} from './sharing.mjs';
import {Router,urlencoded} from 'express';
import {check,hash,key,login,now,query,transaction} from './db.mjs';

export const markets=['IN','US','GB','CA','AU'];
const hex=(v,n=64)=>typeof v==='string'&&v.length===n&&/^[A-F0-9]+$/.test(v);
const notice=1,issuer=process.env.ECHO_AGE_ISSUER;
function settings(){
  try{
    const url=new URL(issuer);
    const approved=(process.env.ECHO_APPROVED_MARKETS||'').split(',');
    if(url.protocol!=='https:'||url.origin!==issuer||!approved.every(c=>markets.includes(c))||
       !process.env.ECHO_OPERATORS||process.env.ECHO_ELIGIBILITY_RELEASE!=='adults-v1')return null;
    const publicKey=createPublicKey(Buffer.from(process.env.ECHO_AGE_PUBLIC_KEY_B64,'base64'));
    if(!staff(new URL(process.env.ECHO_ORIGIN)).some(u=>u.totpHex&&u.roles.includes('security')))return null;
    if(publicKey.asymmetricKeyType!=='rsa'||publicKey.asymmetricKeyDetails.modulusLength<2048)return null;
    return {publicKey,approved};
  }catch{return null;}
}
const config=settings();
export function effective(p){
  const countries=p.countries.filter(c=>config?.approved.includes(c));
  const accountAccess=p.accounts && countries.length>0;
  return {accountAccess,socialAccess:accountAccess&&p.social,eventAccess:accountAccess&&p.events,
    countries,minimumAge:p.minimumAge,revision:p.revision,advertising:false,purchases:false};
}
function valid(grant,p){
  return p.accountAccess && grant && p.countries.includes(grant.country) && grant.threshold>=p.minimumAge &&
    grant.notice===notice && grant.expires>now() && grant.revision===p.revision && grant.authority===hash(issuer);
}
export async function admission(req,p){
  const bearer=req.get('authorization')?.match(/^Bearer ([A-F0-9]{64})$/)?.[1];
  if(!bearer||!p.accountAccess)return null;
  const [grant]=await query('SELECT a.* FROM online_access a JOIN sessions s ON s.hash=a.session_hash WHERE a.session_hash=? AND s.expires>?',[hash(bearer),now()]);
  return valid(grant,p)?grant:null;
}
export async function bindSession(q,token,g){
  if(!g)return;
  await q('INSERT INTO online_access(session_hash,subject,authority,country,threshold,revision,notice,expires) VALUES(?,?,?,?,?,?,?,?)',
    [hash(token),g.subject,g.authority,g.country,g.threshold,g.revision,g.notice,g.expires]);
}
const cookie='__Host-EchoCheck',opts={secure:true,httpOnly:true,sameSite:'lax',path:'/'};
function cookieHash(req){
  const secret=req.get('cookie')?.split(/;\s*/).find(s=>s.startsWith(cookie+'='))?.slice(cookie.length+1);
  check(hex(secret),403);return hash(secret);
}
export function screen(res,heading,body){
  res.set({'Content-Security-Policy':"default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'; form-action 'self'; base-uri 'none'",
    'Cache-Control':'no-store','X-Robots-Tag':'noindex, nofollow'}).type('html').send(
    '<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Echo Heist | '+heading+'</title>'+
    '<style>body{background:#061426;color:#ecf7ff;font:1.06rem/1.6 system-ui;margin:0}main{max-width:39rem;padding:clamp(20px,6vw,72px);margin:auto}h1{line-height:1.08;font-size:2.2rem}strong,a{color:#78f4da}input,button{padding:.9em;border:none;border-radius:.7em;font:inherit}button{background:#ffc859;color:#091328;font-weight:bold;cursor:pointer}label{display:block;margin:1em 0}code{color:#ffc859;overflow-wrap:anywhere;font-size:1.3em}</style><main><strong>ECHO HEIST</strong><h1>'+heading+'</h1>'+body+'</main></html>');
}
export function accessRoutes(backend,policy,limit){
  const r=Router(),status=async()=>effective(await policy());
  const form=urlencoded({extended:false,limit:1024,parameterLimit:5});
  const unavailable=res=>screen(res,'Play as a guest','<p>Online access is unavailable. Your campaign and rewards stay on this device. Return to the game to keep playing.</p>');
  r.get('/api/access/status',limit(30),async(req,res)=>{
    const p=await status();
    res.json({...p,active:!!await admission(req,p)});
  });
  r.get('/access',limit(20),async(req,res)=>{
    const p=await status();
    if(!p.accountAccess)return unavailable(res);
    const device=req.query.device;check(hex(device));
    screen(res,'Choose how to play','<p>Keep playing offline for free without an account. Online accounts are available only to verified adults aged '+p.minimumAge+' or older in approved markets.</p>'+
      '<p>Our age service returns an age threshold, country and private reference. Echo Heist does not ask for a birth date or ID image. Friends and rankings start off.</p>'+
      '<form method="post" action="/access/begin"><input type="hidden" name="device" value="'+device+'">'+
      '<label>Country or region <select name="country" required><option value="">Choose</option>'+p.countries.map(c=>'<option>'+c+'</option>').join('')+'</select></label>'+
      '<label><input type="checkbox" required name="accept" value="yes"> I have read the <a target="_blank" href="/privacy">privacy notice</a> and accept the <a target="_blank" href="/terms">terms</a>.</label><button>Continue to age check</button></form><p>Close this window to stay offline.</p>');
  });
  r.post('/access/begin',limit(8),form,async(req,res)=>{
    const p=await status(),{device,country,accept}=req.body||{};
    check(p.accountAccess&&req.headers.origin===backend.origin&&accept==='yes'&&hex(device)&&p.countries.includes(country),403);
    const nonce=key(),secret=key();
    await query('INSERT INTO access_checks(nonce,browser,device,country,threshold,revision,notice,expires) VALUES(?,?,?,?,?,?,?,?)',
      [hash(nonce),hash(secret),device,country,p.minimumAge,p.revision,notice,now()+600]);
    const params=new URLSearchParams({nonce,country,minimum_age:String(p.minimumAge),return_uri:backend.origin+'/access/return'});
    res.cookie(cookie,secret,{...opts,maxAge:600000}).redirect(303,issuer+'/verify?'+params);
  });
  // Back-channel notification. No proof, bearer or personal data goes into a URL.
  r.post('/api/access/decision',limit(100),async(req,res)=>{
    check(config && typeof req.body?.assertion==='string'&&req.body.assertion.length<8192,403);
    let claim;
    try{
      ({payload:claim}=await jwtVerify(req.body.assertion,config.publicKey,{issuer,audience:backend.origin,
        algorithms:['RS256'],maxTokenAge:'120s',requiredClaims:['iat','exp','sub','jti']}));
    }catch{check(false,403);}
    check(typeof claim.sub==='string'&&claim.sub.length>=8&&claim.sub.length<=256&&claim.exp<=claim.iat+120,403);
    const subject=hash(issuer+'|'+claim.sub);
    if(claim.action==='revoke'){
      await transaction(async q=>{
        await q('INSERT INTO access_revocations(subject,revoked) VALUES(?,?) ON DUPLICATE KEY UPDATE revoked=GREATEST(revoked,VALUES(revoked))',[subject,now()]);
        const affected=await q('SELECT DISTINCT s.id FROM sessions s JOIN online_access a ON s.hash=a.session_hash WHERE a.subject=?',[subject]);
        for(const {id} of affected)await setSharing(q,id,null);
        await q('DELETE FROM access_checks WHERE subject=?',[subject]);
        await q('DELETE FROM online_access WHERE subject=?',[subject]);
      });
      return res.sendStatus(204);
    }
    check(claim.action==='verify'&&hex(claim.nonce)&&claim.verified===true&&claim.adult===true&&
      Number.isInteger(claim.minimum_age)&&claim.minimum_age>=18&&claim.minimum_age<=21&&markets.includes(claim.country),403);
    const result=await query('UPDATE access_checks SET subject=?,confirmed=? WHERE nonce=? AND country=? AND threshold<=? AND expires>? AND subject IS NULL AND NOT EXISTS (SELECT 1 FROM access_revocations WHERE subject=? AND revoked>=?)',
      [subject,claim.iat,hash(claim.nonce),claim.country,claim.minimum_age,now(),subject,claim.iat]);
    check(result.affectedRows===1,403);res.sendStatus(204);
  });
  r.get('/access/return',limit(30),async(req,res)=>{
    const browser=cookieHash(req),code=key(10);
    const result=await query('UPDATE access_checks SET ticket=?,expires=LEAST(expires,?) WHERE browser=? AND subject IS NOT NULL AND expires>? AND ticket IS NULL',
      [hash(code),now()+180,browser,now()]);
    if(!result.affectedRows)return screen(res,'Check not completed','<p>If your verification just completed, refresh this page. Otherwise return to guest play. A code can only be shown once.</p>');
    res.clearCookie(cookie,opts);
    screen(res,'Return to your game','<p>Enter this code on the device that started the check within three minutes.</p><code>'+code+'</code><p>Keep it private. A new check cancels use of this code on your device.</p>');
  });
  r.post('/api/access/activate',limit(8),async(req,res)=>{
    const {code,verifier}=req.body||{};
    check(hex(code,20)&&hex(verifier),403);
    const bearer=req.get('authorization')?.match(/^Bearer ([A-F0-9]{64})$/)?.[1];
    const result=await transaction(async q=>{
      const p=effective(await policy(q,true));
      check(p.accountAccess,403);
      const [g]=await q('SELECT * FROM access_checks WHERE ticket=? AND device=? FOR UPDATE',[hash(code),hash(verifier)]);
      check(g&&g.confirmed&&valid({...g,authority:hash(issuer)},p),403);
      const [revoked]=await q('SELECT revoked FROM access_revocations WHERE subject=? FOR UPDATE',[g.subject]);
      check(!revoked||revoked.revoked<g.confirmed,403);
      await q('DELETE FROM access_checks WHERE ticket=?',[hash(code)]);
      let id;
      if(bearer){
        const [s]=await q('SELECT id FROM sessions WHERE hash=? AND expires>? FOR UPDATE',[hash(bearer),now()]);
        check(s,401);id=s.id;
        await q('DELETE FROM sessions WHERE hash=?',[hash(bearer)]);
      }else{
        id=key(8);
        await q('INSERT INTO players(id,name,created,lastSeen) VALUES(?,?,?,?)',[id,'Runner '+id.slice(0,4),now(),now()]);
      }
      const session=await login(q,id);
      await bindSession(q,session.token,{...g,authority:hash(issuer),expires:now()+30*86400});
      return session;
    });
    res.json(result);
  });
  return r;
}
