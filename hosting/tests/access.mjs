// Runs only inside the disposable Linux service container. No public accounts or network providers.
import assert from 'node:assert/strict';
import http from 'node:http';
import {generateKeyPairSync,randomBytes} from 'node:crypto';
import {SignJWT} from 'jose';
const host='staging.echo.invalid',origin='https://'+host,issuer='https://age.example.invalid';
assert.equal(process.env.ECHO_ORIGIN,origin);
assert.equal(process.env.ECHO_ISOLATED_TEST,'1');
const {privateKey,publicKey}=generateKeyPairSync('rsa',{modulusLength:2048});
const bytes=n=>randomBytes(n).toString('hex').toUpperCase();
Object.assign(process.env,{PORT:'3002',ECHO_ISOLATED_TEST:'0',ECHO_AGE_ISSUER:issuer,
 ECHO_AGE_PUBLIC_KEY_B64:Buffer.from(publicKey.export({type:'spki',format:'pem'})).toString('base64'),
 ECHO_APPROVED_MARKETS:'IN,GB',ECHO_SOCIAL_MARKETS:'IN',ECHO_EVENT_MARKETS:'IN',ECHO_ELIGIBILITY_RELEASE:'adults-v1',
 ECHO_OPERATORS:JSON.stringify([{id:'safety',digest:bytes(32),roles:['security'],totpHex:bytes(20)}])});
const {default:nodemailer}=await import('nodemailer');
let sent;
nodemailer.createTransport=options=>{
 assert.equal(options.secure,true);assert.equal(options.tls.rejectUnauthorized,true);
 return {sendMail:async msg=>{sent=msg;}};
};
Object.assign(process.env,{ECHO_SMTP_USER:'echoheist@cxsource.tech',ECHO_SMTP_PASSWORD:bytes(24),
 ECHO_EMAIL_SECRET:bytes(32),GOOGLE_CLIENT_ID:'test-id',GOOGLE_CLIENT_SECRET:bytes(24),
 APPLE_CLIENT_ID:'test-service',APPLE_CLIENT_SECRET:bytes(24)});
const {query,hash,now}=await import('./db.mjs');
const {changePolicy,policy}=await import('./launch.mjs');
const set=async (other={})=>changePolicy({revision:(await policy()).revision,reason:'Controlled adult eligibility test',
 settings:{accounts:true,social:false,events:false,countries:['IN','US'],minimumAge:18,...other}},'safety');
await set();
await import('./server.mjs');
let address=10;
function call(path,status=200,body=null,extra={},method=body?'POST':'GET'){
 return new Promise((resolve,reject)=>{
  const req=http.request({hostname:'127.0.0.1',port:3002,path,method,headers:{
   Host:host,Origin:origin,'X-Forwarded-Proto':'https','X-Forwarded-For':'192.0.2.'+address,'Content-Type':'application/json',...extra}},res=>{
   let raw='';res.on('data',chunk=>raw+=chunk);res.on('end',()=>{
    try{assert.equal(res.statusCode,status,path+' returned '+res.statusCode+' expected '+status);
     resolve({raw,h:res.headers,json:()=>JSON.parse(raw)});}catch(e){reject(e);}
   });
  });
  req.on('error',reject);req.end(body?(typeof body==='string'?body:JSON.stringify(body)):undefined);
 });
}
const form={'Content-Type':'application/x-www-form-urlencoded'};
const subject=bytes(16);
async function sign(fields){
 return new SignJWT(fields).setProtectedHeader({alg:'RS256'}).setSubject(subject).setIssuer(issuer).setAudience(origin)
  .setIssuedAt().setExpirationTime('90s').setJti(bytes(16)).sign(privateKey);
}
const decide=async (fields,status)=>call('/api/access/decision',status,{assertion:await sign(fields)});
async function enroll(){
 address++;
 const verifier=bytes(32),device=hash(verifier);
 const accessPage=await call('/access?device='+device);
 assert(accessPage.h['content-security-policy'].includes("form-action 'self' "+issuer+";"));
 await call('/access/begin',403,'device='+device+'&country=US&accept=yes',form);
 const start=await call('/access/begin',303,'device='+device+'&country=IN&accept=yes',form);
 const cookie=start.h['set-cookie'][0].split(';')[0];
 const nonce=new URL(start.h.location).searchParams.get('nonce');
 const proof={nonce,action:'verify',verified:true,adult:true,minimum_age:18,country:'IN'};
 for(const change of [{adult:false},{country:'US'},{minimum_age:13},{verified:false}])await decide({...proof,...change},403);
 await decide(proof,204);await decide(proof,403);
 const html=await call('/access/return',200,null,{Cookie:cookie});
 const code=html.raw.match(/<code>([0-9A-F]{20})<\/code>/)[1];
 assert(!(await call('/access/return',200,null,{Cookie:cookie})).raw.includes(code));
 await call('/api/access/activate',403,{code,verifier:bytes(32)});
 const {token,...access}= (await call('/api/access/activate',200,{code,verifier})).json();
 await call('/api/access/activate',403,{code,verifier});
 const auth={Authorization:'Bearer '+token};
 const status=(await call('/api/access/status',200,null,auth)).json();
 assert(status.active);
 for(const field of ['active','accountAccess','socialAccess','eventAccess','minimumAge'])assert.equal(access[field],status[field]);
 return auth;
}
for(const page of ['/privacy','/terms','/cookies','/community','/support','/delete-account/'])assert((await call(page)).raw.includes('Echo Heist'));
assert.deepEqual((await call('/api/access/status')).json().countries,['IN']);
await call('/api/access/decision',403,{assertion:'unverified'});
await call('/api/guest',403,{age:99,country:'IN'});
await call('/api/me',403);
const first=await enroll();
await call('/api/me',200,null,first);
await call('/api/guest/',403,{},first);
await call('/api/board?level=1&mode=1&kind=campaign',403,null,first);
await call('/api/checkin',403,{},first);
await set({social:true,events:true,overrides:{IN:{minimumAge:21,social:false,events:true}}});
const restricted=(await call('/access?device='+bytes(32))).raw;
assert(restricted.includes('IN · 21+'));
await set({social:true,events:true});
await call('/api/me',403,null,first);
await call('/api/privacy',200,null,first);
let second=await enroll();
for(const name of ['Google','Apple']){
 await call('/signin/'+name,403);
 const ticket=(await call('/api/auth/start',200,{name},second)).json().code;
 const start='/signin/'+name+'?start='+ticket;
 const redirect=await call(start,302);
 const params=new URL(redirect.h.location).searchParams;
 assert.equal(params.get('redirect_uri'),origin+'/callback/'+name);
 assert(params.get('state')&&params.get('nonce'));
 assert.equal(params.get('scope'),name==='Google'?'openid':null);
 if(name==='Google')assert.equal(params.get('code_challenge_method'),'S256');
 await call(start,403);
 const cookie=redirect.h['set-cookie'][0].split(';')[0];
 await call('/callback/'+name+'?code=bad&state=wrong',400,null,{Cookie:cookie});
}
const msg={email:'qa@echo.invalid'};
await call('/api/email',403,msg);
await call('/api/email',400,{email:'invalid'},second);
await call('/api/email',204,msg,second);
assert.equal(sent.to,msg.email);
await call('/api/email',429,msg,second);
const code=sent.text.match(/code is ([A-F0-9]{16})/)[1];
const other=await enroll();
await call('/api/provider',400,{code,restore:true},other);
const linked=(await call('/api/provider',200,{code,restore:false},second)).json();
await call('/api/me',403,null,second);
second={Authorization:'Bearer '+linked.token};
await call('/api/provider',400,{code,restore:false},second);
assert.equal((await call('/api/me',200,null,second)).json().emailLinked,true);
await query('DELETE FROM mail_cooldowns');
await call('/api/email',204,msg,other);
const recovered=(await call('/api/provider',200,{code:sent.text.match(/code is ([A-F0-9]{16})/)[1],restore:true},other)).json();
assert.equal(recovered.id,linked.id);
console.log('PASS session-bound Apple and Google redirects, mismatched state denial, email link, cooldown, restore and replay rejection');
await call('/api/checkin',200,{},second);
await call('/api/board?level=1&mode=1&kind=campaign',200,null,second);
const choices=(await call('/api/privacy',200,null,second)).json();
await call('/api/privacy',200,{...choices,social:true,rankings:true},second,'PUT');
await decide({action:'revoke'},204);
await call('/api/me',403,null,second);
assert.equal((await call('/api/privacy',200,null,second)).json().social,false);
await call('/api/account',204,null,second,'DELETE');
await call('/api/account',204,null,first,'DELETE');
console.log('PASS signed eligibility, region and age refusal, device binding, replay rejection, policy and sharing withdrawal, deletion');
process.exit(0);
