import {bindSession} from './eligibility.mjs';
import {mailSettings,sendCode} from './email.mjs';
import { Router } from 'express';
import { createRemoteJWKSet,jwtVerify } from 'jose';
import { check, hash, key, login, now, query, transaction } from './db.mjs';

const providersByName={
  Google:{issuer:'https://accounts.google.com',authorize:'https://accounts.google.com/o/oauth2/v2/auth',
    token:'https://oauth2.googleapis.com/token',keys:'https://www.googleapis.com/oauth2/v3/certs'},
  Apple:{issuer:'https://appleid.apple.com',authorize:'https://appleid.apple.com/auth/authorize',
    token:'https://appleid.apple.com/auth/token',keys:'https://appleid.apple.com/auth/keys'}
};

export function providers(origin) {
  const routes=Router(),enabled=new Set();
  const mail=mailSettings();
  if(mail){
    enabled.add('Email');
    routes.post('/api/email',async(req,res)=>{
      await sendCode(req,mail);res.sendStatus(204);
    });
  }
  routes.post('/api/auth/start',async(req,res)=>{
    const name=req.body?.name;
    check((name==='Google'||name==='Apple')&&enabled.has(name));
    const code=key();
    await query('INSERT INTO sign_in_codes(digest,provider,session_hash,expires) VALUES(?,?,?,?)',
      [hash(code),name,req.sessionHash,now()+120]);
    res.json({code});
  });
  for(const [name,cfg] of Object.entries(providersByName)){
    const id=process.env[name.toUpperCase()+'_CLIENT_ID'],secret=process.env[name.toUpperCase()+'_CLIENT_SECRET'];
    if(origin.protocol!=='https:'||!id||!secret)continue;
    enabled.add(name);
    const keys=createRemoteJWKSet(new URL(cfg.keys));
    const redirect=origin.origin+'/callback/'+name,cookie='__Host-Echo'+name;
    const options={httpOnly:true,secure:true,sameSite:'lax',path:'/'};
    routes.get('/signin/'+name,async(req,res)=>{
      const start=req.query.start;
      check(typeof start==='string'&&/^[A-F0-9]{64}$/.test(start),403);
      const state=key(),verifier=key(),nonce=key();
      const rotated=await query('UPDATE sign_in_codes SET digest=?,expires=? WHERE digest=? AND provider=? AND subject IS NULL AND expires>?',
        [hash(state),now()+300,hash(start),name,now()]);
      check(rotated.affectedRows===1,403);
      const params=new URLSearchParams({client_id:id,redirect_uri:redirect,response_type:'code',state,nonce,response_mode:'query'});
      if(name==='Google'){
        params.set('scope','openid');
        params.set('code_challenge_method','S256');
        params.set('code_challenge',Buffer.from(hash(verifier),'hex').toString('base64url'));
      }
      res.cookie(cookie,[state,verifier,nonce].join('.'),{...options,maxAge:300000});
      res.redirect(cfg.authorize+'?'+params);
    });
    routes.get('/callback/'+name,async(req,res)=>{
      const value=(req.get('cookie')||'').split(/;\s*/).find(v=>v.startsWith(cookie+'='))?.slice(cookie.length+1);
      res.clearCookie(cookie,options);
      check(value&&/^[0-9A-F]{64}(\.[0-9A-F]{64}){2}$/.test(value));
      const [state,verifier,nonce]=value.split('.');
      check(req.query.state===state&&typeof req.query.code==='string'&&req.query.code.length<=4096);
      const body=new URLSearchParams({code:req.query.code,client_id:id,client_secret:secret,redirect_uri:redirect,grant_type:'authorization_code'});
      if(name==='Google')body.set('code_verifier',verifier);
      let subject;
      try {
        const response=await fetch(cfg.token,{method:'POST',body,redirect:'error',signal:AbortSignal.timeout(8000)});
        if(!response.ok)throw Error();
        const {id_token}=await response.json();
        const {payload}=await jwtVerify(id_token,keys,{issuer:cfg.issuer,audience:id,algorithms:['RS256'],requiredClaims:['exp','iat','sub','nonce']});
        if(payload.nonce!==nonce||!payload.sub||(payload.azp&&payload.azp!==id))throw Error();
        subject=hash(payload.sub);
      }catch{return res.status(401).send('Sign-in failed. Return to Echo Heist and try again.')}
      const code=key(8);
      const result=await query('UPDATE sign_in_codes SET digest=?,subject=?,expires=? WHERE digest=? AND provider=? AND subject IS NULL AND expires>?',
        [hash(code),subject,now()+180,hash(state),name,now()]);
      check(result.affectedRows===1,403);
      res.set('Content-Security-Policy',"default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'").type('html')
        .send('<meta name="viewport" content="width=device-width, initial-scale=1"><title>Echo Heist</title><body style="background:#071224;color:white;font:20px system-ui;padding:8%"><h1>Echo Heist</h1><p>Enter this code in your game within three minutes.</p><strong style="color:#67ffe0">'+code+'</strong><p>Keep this code private. If you did not request it, close this page.</p>');
    });
  }
  routes.post('/api/provider',async(req,res)=>{
    const code=req.body?.code;
    check(typeof code==='string'&&/^[a-fA-F0-9]{16}$/.test(code));
    const ticket=await transaction(async q=>{
      const digest=hash(code.toUpperCase());
      const [t]=await q('SELECT provider,subject AS sub FROM sign_in_codes WHERE digest=? AND session_hash=? AND expires>? AND subject IS NOT NULL FOR UPDATE',[digest,req.sessionHash,now()]);
      check(t&&enabled.has(t.provider));
      await q('DELETE FROM sign_in_codes WHERE digest=?',[digest]);
      return t;
    });
    const {provider,sub}=ticket;
    const result=await transaction(async q=>{
      const [existing]=await q('SELECT id FROM providers WHERE provider=? AND sub=? FOR UPDATE',[provider,sub]);
      if(existing)check(existing.id===req.player||req.body.restore===true,409);
      else {
        check(!req.body.restore,409);
        try {await q('INSERT INTO providers(provider,sub,id) VALUES(?,?,?)',[provider,sub,req.player]);}
        catch(e){if(e.code==='ER_DUP_ENTRY')check(false,409);throw e;}
      }
      const session=await login(q,existing?.id||req.player);
      await bindSession(q,session.token,req.grant);
      await q('DELETE FROM sessions WHERE hash=?',[req.sessionHash]);
      return session;
    });
    res.json(result);
  });
  return {routes,enabled};
}
