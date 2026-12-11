// No database or network connection. Use real MIME generation with simulated Google endpoints.
import assert from 'node:assert/strict';
import test from 'node:test';
import {randomBytes} from 'node:crypto';
import nodemailer from 'nodemailer';
Object.assign(process.env,{DB_NAME:'unused',DB_HOST:'unused.invalid',DB_USER:'unused',DB_PASSWORD:'unused'});
const {mailSettings}=await import('../email.mjs');
const env={ECHO_EMAIL_PROVIDER:'gmail',ECHO_EMAIL_SECRET:randomBytes(32).toString('hex'),
  ECHO_GMAIL_CLIENT_ID:'sender.invalid',ECHO_GMAIL_CLIENT_SECRET:'sender-secret',ECHO_GMAIL_REFRESH_TOKEN:'grant',
  GOOGLE_CLIENT_ID:'player.invalid',ECHO_SMTP_USER:'echoheist@cxsource.tech',ECHO_SMTP_PASSWORD:'other'};
const message={to:'player+1@example.invalid',subject:'Your Echo Heist sign-in code',text:'Your code is 0011223344556677.'};
const scope='https://www.googleapis.com/auth/gmail.send';
const grant={scope,access_token:'temporary',expires_in:3600,token_type:'Bearer'};
const auth='https://oauth2.googleapis.com/token',post='https://gmail.googleapis.com/gmail/v1/users/me/messages/send';

test('configuration never falls back to SMTP on Gmail errors or shares the player client',()=>{
  for(const field of ['ECHO_EMAIL_SECRET','ECHO_GMAIL_CLIENT_ID','ECHO_GMAIL_CLIENT_SECRET','ECHO_GMAIL_REFRESH_TOKEN'])
    assert.equal(mailSettings({...env,[field]:''}),null);
  assert.equal(mailSettings({...env,ECHO_EMAIL_PROVIDER:'unknown'}),null);
  assert.equal(mailSettings({...env,GOOGLE_CLIENT_ID:env.ECHO_GMAIL_CLIENT_ID}),null);
  assert.equal(mailSettings({...env,ECHO_EMAIL_PROVIDER:undefined}).secret,env.ECHO_EMAIL_SECRET);
});
test('pre-existing Hostinger configuration still requires authenticated TLS',async t=>{
  t.mock.method(nodemailer,'createTransport',options=>{
    assert.equal(options.host,'smtp.hostinger.com');
    assert.equal(options.port,465);
    assert.equal(options.secure,true);
    assert.equal(options.tls.rejectUnauthorized,true);
    assert.equal(options.auth.user,env.ECHO_SMTP_USER);
    return {sendMail:async data=>assert.equal(data.from.address,env.ECHO_SMTP_USER)};
  });
  await mailSettings({...env,ECHO_EMAIL_PROVIDER:undefined}).send(message);
});
test('only send scope, one refresh across concurrent requests, correct MIME and fixed endpoints',async t=>{
  let refreshes=0,deliveries=0;
  t.mock.method(globalThis,'fetch',async(url,req)=>{
    assert.equal(req.method,'POST');
    assert.equal(req.redirect,'error');
    assert(req.signal instanceof AbortSignal);
    if(url===auth){
      refreshes++;
      assert.deepEqual(Object.fromEntries(req.body),{grant_type:'refresh_token',client_id:'sender.invalid',
        client_secret:'sender-secret',refresh_token:'grant'});
      await new Promise(resolve=>setImmediate(resolve));
      return Response.json(grant);
    }
    assert.equal(url,post);
    assert.equal(req.headers.Authorization,'Bearer temporary');
    const {raw}=JSON.parse(req.body);
    assert.match(raw,/^[A-Za-z0-9_-]+$/);
    const body=Buffer.from(raw,'base64url').toString();
    assert(body.includes('<echoheist@cxsource.tech>'));
    assert(body.includes('To: '+message.to+'\r\n'));
    assert(body.includes('Subject: '+message.subject+'\r\n'));
    assert(body.includes('\r\n\r\n'+message.text));
    assert(!/sender-secret|temporary|grant|Bcc:/i.test(body));
    deliveries++;
    return Response.json({id:'sent'});
  });
  const mail=mailSettings(env);
  await Promise.all([mail.send(message),mail.send(message)]);
  await mail.send(message);
  assert.equal(refreshes,1);
  assert.equal(deliveries,3);
});
test('unapproved scopes, rejected refreshes and malformed grants never deliver mail',async t=>{
  const replies=[Response.json({}, {status:400}),...[
    {scope:scope+' openid'},{scope:undefined},{access_token:''},{expires_in:0},{token_type:'other'}
  ].map(change=>Response.json({...grant,...change}))];
  t.mock.method(globalThis,'fetch',async url=>{assert.equal(url,auth);return replies.shift()});
  const mail=mailSettings(env);
  for(let i=0;i<6;i++)await assert.rejects(mail.send(message),{status:503});
  assert.equal(replies.length,0);
});
test('a rejected access token is discarded, failed delivery is never retried automatically',async t=>{
  const calls=[];
  t.mock.method(globalThis,'fetch',async url=>{
    calls.push(url);
    return url===auth?Response.json(grant):Response.json({}, {status:calls.length===2?401:200});
  });
  const mail=mailSettings(env);
  await assert.rejects(mail.send(message),{status:503});
  assert.deepEqual(calls,[auth,post]);
  await assert.rejects(mail.send(message),{status:503});
  assert.deepEqual(calls,[auth,post,auth,post]);
});
