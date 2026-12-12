import {bindSession,googleSaveSession,googleSavesOpen} from './eligibility.mjs';
import {mailSettings,sendCode} from './email.mjs';
import { Router } from 'express';
import {registrationOpen,encodeClaims,readClaims,captureClaims} from './registration.mjs';
import { createRemoteJWKSet,jwtVerify } from 'jose';
import { check, hash, key, login, now, query, transaction } from './db.mjs';

const providersByName={
  Google:{issuer:'https://accounts.google.com',authorize:'https://accounts.google.com/o/oauth2/v2/auth',
    token:'https://oauth2.googleapis.com/token',keys:'https://www.googleapis.com/oauth2/v3/certs'},
  Apple:{issuer:'https://appleid.apple.com',authorize:'https://appleid.apple.com/auth/authorize',
    token:'https://appleid.apple.com/auth/token',keys:'https://appleid.apple.com/auth/keys'}
};

export function providers(origin) {
  const routes=Router(),entry=Router(),enabled=new Set();
  entry.delete('/api/google/session',async(req,res)=>{
    check(await googleSaveSession(req),401);
    await query('DELETE FROM sessions WHERE hash=?',[hash(req.get('authorization').slice(7))]);
    res.sendStatus(204);
  });
  entry.post('/api/google/start',async(req,res)=>{
    check(enabled.has('Google') && googleSavesOpen(),503);
    check(req.body?.eligible===true,403);
    const code=key(),verifier=key();
    await query('INSERT INTO google_signin_attempts(digest,device,expires) VALUES(?,?,?)',[hash(code),hash(verifier),now()+300]);
    res.json({code,verifier});
  });
  entry.post('/api/google/finish',async(req,res)=>{
    check(enabled.has('Google') && googleSavesOpen(),503);
    const {code,verifier}=req.body||{};
    check(typeof code==='string' && /^[A-F0-9]{16}$/.test(code) && typeof verifier==='string' && /^[A-F0-9]{64}$/.test(verifier));
    const redeem=()=>transaction(async q=>{
      const digest=hash(code);
      const [attempt]=await q('SELECT subject FROM google_signin_attempts WHERE digest=? AND device=? AND expires>? FOR UPDATE',[digest,hash(verifier),now()]);
      check(attempt?.subject);
      const [linked]=await q("SELECT id FROM providers WHERE provider='Google' AND sub=? FOR UPDATE",[attempt.subject]);
      const id=linked?.id||key(8);
      if(!linked){
        await q('INSERT INTO players(id,name,created,lastSeen) VALUES(?,?,?,?)',[id,'Runner '+id.slice(0,4),now(),now()]);
        await q("INSERT INTO providers(provider,sub,id) VALUES('Google',?,?)",[attempt.subject,id]);
      }
      const session=await login(q,id);
      if(registrationOpen()){
        const [defaults]=await q('SELECT details FROM google_pending_defaults WHERE digest=?',[digest]);
        const [complete]=await q('SELECT username FROM player_registration WHERE player_id=?',[id]);
        if(defaults && !complete)await captureClaims(q,id,readClaims(defaults.details));
        await q('DELETE FROM google_pending_defaults WHERE digest=?',[digest]);
      }
      await q('INSERT INTO google_save_sessions(session_hash) VALUES(?)',[hash(session.token)]);
      await q('DELETE FROM google_signin_attempts WHERE digest=?',[digest]);
      return {...session,created:!linked};
    });
    // Two devices can finish the same Google identity's first sign-in concurrently.
    let result;
    try{result=await redeem();}catch(e){
      if(e.code!=='ER_LOCK_DEADLOCK' && e.code!=='ER_DUP_ENTRY')throw e;
      result=await redeem();
    }
    res.json(result);
  });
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
    const authorize=async(req,res,privateSave)=>{
      const start=req.query.start;
      check(typeof start==='string'&&/^[A-F0-9]{64}$/.test(start),403);
      const state=key(),verifier=key(),nonce=key();
      const rotated=privateSave
        ?await query('UPDATE google_signin_attempts SET digest=?,expires=? WHERE digest=? AND subject IS NULL AND expires>?',[hash(state),now()+300,hash(start),now()])
        :await query('UPDATE sign_in_codes SET digest=?,expires=? WHERE digest=? AND provider=? AND subject IS NULL AND expires>?',
        [hash(state),now()+300,hash(start),name,now()]);
      check(rotated.affectedRows===1,403);
      const params=new URLSearchParams({client_id:id,redirect_uri:redirect,response_type:'code',state,nonce,response_mode:'query'});
      if(name==='Google'){
        params.set('scope',privateSave && registrationOpen()?'openid email profile':'openid');
        params.set('code_challenge_method','S256');
        params.set('code_challenge',Buffer.from(hash(verifier),'hex').toString('base64url'));
      }
      res.cookie(privateSave?cookie+'Save':cookie,[state,verifier,nonce].join('.'),{...options,maxAge:300000});
      res.redirect(cfg.authorize+'?'+params);
    };
    const readCookie=(req,label)=>(req.get('cookie')||'').split(/;\s*/).find(v=>v.startsWith(label+'='))?.slice(label.length+1);
    const callback=async(req,res,privateSave)=>{
      const label=privateSave?cookie+'Save':cookie;
      const value=readCookie(req,label);
      res.clearCookie(label,options);
      check(value&&/^[0-9A-F]{64}(\.[0-9A-F]{64}){2}$/.test(value));
      const [state,verifier,nonce]=value.split('.');
      check(req.query.state===state);
      if(req.query.error==='access_denied'){
        if(privateSave)await query('DELETE FROM google_signin_attempts WHERE digest=? AND subject IS NULL',[hash(state)]);
        else await query('DELETE FROM sign_in_codes WHERE digest=? AND provider=? AND subject IS NULL',[hash(state),name]);
        return res.type('html').send('<meta name="viewport" content="width=device-width,initial-scale=1"><title>Echo Heist</title><main><h1>Sign-in cancelled</h1><p>Return to Echo Heist to play as a guest or start a new sign-in. Your progress is safe.</p></main>');
      }
      check(typeof req.query.code==='string'&&req.query.code.length<=4096);
      const body=new URLSearchParams({code:req.query.code,client_id:id,client_secret:secret,redirect_uri:redirect,grant_type:'authorization_code'});
      if(name==='Google')body.set('code_verifier',verifier);
      let subject,claims;
      try {
        const response=await fetch(cfg.token,{method:'POST',body,redirect:'error',signal:AbortSignal.timeout(8000)});
        if(!response.ok)throw Error();
        const {id_token}=await response.json();
        const {payload}=await jwtVerify(id_token,keys,{issuer:cfg.issuer,audience:id,algorithms:['RS256'],requiredClaims:['exp','iat','sub','nonce']});
        if(payload.nonce!==nonce||!payload.sub||(payload.azp&&payload.azp!==id))throw Error();
        subject=hash(payload.sub);
        if(privateSave)claims=encodeClaims(payload);
      }catch{return res.status(401).send('Sign-in failed. Return to Echo Heist and try again.')}
      const code=key(8);
      const result=privateSave
        ?await transaction(async q=>{
          const row=await q('UPDATE google_signin_attempts SET digest=?,subject=?,expires=? WHERE digest=? AND subject IS NULL AND expires>?',[hash(code),subject,now()+180,hash(state),now()]);
          if(row.affectedRows && claims)await q('INSERT INTO google_pending_defaults(digest,details,expires) VALUES(?,?,?)',[hash(code),claims,now()+180]);
          return row;
        })
        :await query('UPDATE sign_in_codes SET digest=?,subject=?,expires=? WHERE digest=? AND provider=? AND subject IS NULL AND expires>?',
        [hash(code),subject,now()+180,hash(state),name,now()]);
      check(result.affectedRows===1,403);
      res.set('Content-Security-Policy',"default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'").type('html')
        .send('<meta name="viewport" content="width=device-width, initial-scale=1"><title>Echo Heist</title><body style="background:#071224;color:white;font:20px system-ui;padding:8%"><h1>Echo Heist</h1><p>Enter this code in your game within three minutes.</p><strong style="color:#67ffe0">'+code+'</strong><p>Keep this code private. If you did not request it, close this page.</p>');
    };
    routes.get('/signin/'+name,(req,res)=>authorize(req,res,false));
    routes.get('/callback/'+name,(req,res)=>callback(req,res,false));
    if(name==='Google'){
      entry.get('/signin/Google',async(req,res,next)=>{
        const start=req.query.start;
        if(!googleSavesOpen() || typeof start!=='string' || !/^[A-F0-9]{64}$/.test(start))return next();
        const pending=await query('SELECT 1 FROM google_signin_attempts WHERE digest=? AND expires>?',[hash(start),now()]);
        if(!pending.length)return next();
        return authorize(req,res,true);
      });
      entry.get('/callback/Google',(req,res,next)=>{
        const value=readCookie(req,cookie+'Save');
        if(!value || value.split('.')[0]!==req.query.state)return next();
        check(googleSavesOpen(),503);
        return callback(req,res,true);
      });
    }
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
  return {routes,entry,enabled};
}
