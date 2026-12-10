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
  for(const [name,cfg] of Object.entries(providersByName)){
    const id=process.env[name.toUpperCase()+'_CLIENT_ID'],secret=process.env[name.toUpperCase()+'_CLIENT_SECRET'];
    if(origin.protocol!=='https:'||!id||!secret)continue;
    enabled.add(name);
    const keys=createRemoteJWKSet(new URL(cfg.keys));
    const redirect=origin.origin+'/callback/'+name,cookie='__Host-Echo'+name;
    const options={httpOnly:true,secure:true,sameSite:'lax',path:'/'};
    routes.get('/signin/'+name,(req,res)=>{
      const state=key(),verifier=key(),nonce=key();
      const params=new URLSearchParams({client_id:id,redirect_uri:redirect,response_type:'code',scope:'openid',state,nonce,response_mode:'query'});
      if(name==='Google'){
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
      await query('INSERT INTO login_codes(hash,provider,sub,expires) VALUES(?,?,?,?)',[hash(code),name,subject,now()+180]);
      res.set('Content-Security-Policy',"default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'").type('html')
        .send('<meta name="viewport" content="width=device-width, initial-scale=1"><title>Echo Heist</title><body style="background:#071224;color:white;font:20px system-ui;padding:8%"><h1>Echo Heist</h1><p>Enter this code in your game within three minutes.</p><strong style="color:#67ffe0">'+code+'</strong><p>Keep this code private. If you did not request it, close this page.</p>');
    });
  }
  routes.post('/api/provider',async(req,res)=>{
    const code=req.body?.code;
    check(typeof code==='string'&&/^[a-fA-F0-9]{16}$/.test(code));
    const ticket=await transaction(async q=>{
      const digest=hash(code.toUpperCase());
      const [t]=await q('SELECT provider,sub FROM login_codes WHERE hash=? AND expires>? FOR UPDATE',[digest,now()]);
      check(t&&enabled.has(t.provider));
      await q('DELETE FROM login_codes WHERE hash=?',[digest]);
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
      return login(q,existing?.id||req.player);
    });
    res.json(result);
  });
  return {routes,enabled};
}
