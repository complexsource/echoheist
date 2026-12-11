import {setSharing} from './sharing.mjs';
import {Router, urlencoded} from 'express';
import {check, now, hash, query, transaction} from './db.mjs';

// Distribution and legal approval live outside the dashboard. Operators can
// narrow the allowed set, but cannot override a missing approval or proof.
import {effective,markets,admission} from './eligibility.mjs';
export {effective,markets};
const base={countries:[],minimumAge:18,accounts:false,social:false,events:false};
const defaults={...base,revision:0};
export function validatePolicy(body) {
  check(body && typeof body==='object' && !Array.isArray(body));
  const {countries,minimumAge,accounts,social,events}=body;
  check(Array.isArray(countries) && countries.length<=markets.length && new Set(countries).size===countries.length &&
    countries.every(c=>markets.includes(c)));
  check(Number.isInteger(minimumAge) && minimumAge>=18 && minimumAge<=21);
  check([accounts,social,events].every(v=>typeof v==='boolean') && (accounts||!social&&!events));
  check(!accounts || countries.length>0);
  check(Object.keys(body).every(k=>Object.hasOwn(base,k)));
  return {countries:[...countries].sort(),minimumAge,accounts,social,events};
}
export async function policy(q=query,locked=false) {
  const [row]=await q('SELECT revision,settings FROM launch_policy WHERE id=1'+(locked?' FOR UPDATE':''));
  return row?{...validatePolicy(JSON.parse(row.settings)),revision:row.revision}:defaults;
}
export async function changePolicy(input,operator) {
  const {reason,revision,settings}=input||{};
  check(typeof reason==='string' && reason.trim().length>=8 && reason.length<=140);
  const value=validatePolicy(settings);
  return transaction(async q=>{
    const old=await policy(q,true);
    check(old.revision===revision,409);
    const {revision:ignored,...before}=old;
    await q('UPDATE launch_policy SET revision=revision+1, settings=? WHERE id=1',[JSON.stringify(value)]);
    await q('INSERT INTO launch_history(revision,operator_id,changed_at,previous_settings,settings,reason) VALUES(?,?,?,?,?,?)',
      [revision+1,operator,now(),JSON.stringify(before),JSON.stringify(value),reason.trim()]);
    return {...value,revision:revision+1};
  });
}
export function releaseGuard(origin) {
  const sandbox=['localhost','127.0.0.1'].includes(origin.hostname) ||
    origin.origin==='https://staging.echo.invalid' && process.env.ECHO_ISOLATED_TEST==='1';
  return async function guard(req,res,next) {
    const path=req.originalUrl.split('?')[0];
    if(req.method==='DELETE' && ['/api/account','/api/privacy','/api/sessions/others'].includes(path))return next();
    if(req.method==='GET' && path==='/api/privacy')return next();
    const current=await policy(),p=sandbox?current:effective(current);
    if(!sandbox){
      if(!p.accountAccess||path==='/api/guest')return res.status(403).json({error:'private_play'});
      // Browser OAuth navigations carry single-use, device-bound start and state tickets.
      if(req.method==='GET'&&/^\/(signin|callback)\/(Google|Apple)$/.test(path))return next();
      req.grant=await admission(req,p);
      if(!req.grant)return res.status(403).json({error:'verification_required'});
    }
    if(!sandbox||p.revision>0){
      if(sandbox&&!p.accounts)return res.sendStatus(403);
      const social=sandbox?p.social:p.socialAccess,events=sandbox?p.events:p.eventAccess;
      if(!social && /^\/privacy\/?$/i.test(req.path) && (req.body?.social || req.body?.rankings))return res.sendStatus(403);
      if(/^\/(?:friends?|challenges?|ghost|board)(?:\/|$)/i.test(req.path) && !social)return res.sendStatus(403);
      if(!events && (/^\/checkin\/?$/i.test(req.path) || (req.body?.kind||req.query?.kind) && (req.body?.kind||req.query.kind)!=='campaign'))return res.sendStatus(403);
    }
    next();
  };
}

export function privacy(origin,limit){
  const router=Router();
  const head='<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Echo Heist | Delete account</title><style>body{max-width:36rem;padding:4rem 1.5rem;margin:auto;background:#071629;color:#f4f8fc;font:1.06rem/1.55 system-ui}h1{line-height:1.15}strong{color:#61f6db}input,button{font:inherit;border:0;border-radius:.6rem;padding:.8rem}input[type=password]{box-sizing:border-box;width:100%}button{background:#ffc452;font-weight:700;margin-top:1.4rem}label{display:block;margin:1rem 0}a{color:#6df8e5}</style><main><strong>ECHO HEIST</strong>';
  router.use((req,res,next)=>{
    res.set({'Cache-Control':'no-store','Content-Security-Policy':"default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'"});next();
  });
  router.get('/',(req,res)=>res.type('html').send(head+
    '<h1>Manage your online account</h1><p><a href="/privacy">Privacy notice</a> · <a href="/support">Support and appeals</a></p><p><a href="/delete-account/withdraw">Stop sharing and keep your save</a></p><h2>Delete your online account</h2><p>This permanently removes your cloud save, friends, account links, sessions and scores. Local progress on your devices stays separate. Security reports may be retained without your account link. Backup copies expire under the backup retention policy.</p>'+
    '<p>On a signed-in device, go to Crew, then Account and Delete account. You can also confirm here with your 32-character recovery code. Device pairing codes cannot delete accounts.</p>'+
    '<form method="post" action="/delete-account/"><label>Recovery code<input type="password" autocomplete="off" required name="code" maxlength="32" minlength="32" pattern="[a-fA-F0-9]{32}"></label>'+
    '<label><input type="checkbox" required name="confirm" value="yes"> I understand that I cannot undo this.</label><button>Delete online account</button></form></main></html>'));
  router.get('/withdraw',(req,res)=>res.type('html').send(head+
    '<h1>Stop sharing</h1><p>Remove friend links and invitations, stop sharing replays and hide your scores from rankings. This keeps your cloud save, scores and block list. People may already have copies of previously shared information.</p>'+
    '<form method="post" action="/delete-account/withdraw"><label>Recovery code<input type="password" autocomplete="off" required name="code" maxlength="32" minlength="32" pattern="[a-fA-F0-9]{32}"></label>'+
    '<label><input type="checkbox" required name="confirm" value="yes"> Remove my friend links and stop sharing.</label><button>Stop sharing</button></form></main></html>'));
  router.post('/withdraw',limit(5),urlencoded({extended:false,limit:1024,parameterLimit:2}),async(req,res)=>{
    check(req.headers.origin===origin.origin,403);
    const {code,confirm}=req.body||{};
    check(confirm==='yes' && typeof code==='string' && /^[0-9a-f]{32}$/i.test(code));
    await transaction(async q=>{
      const [p]=await q('SELECT id FROM players WHERE recovery=? AND recoveryUntil>=? FOR UPDATE',[hash(code.toUpperCase()),now()]);
      check(p);
      await setSharing(q,p.id,null);
    });
    res.type('html').send(head+'<h1>Sharing stopped</h1><p>Your progress remains on your account.</p></main></html>');
  });
  router.post('/',limit(5),urlencoded({extended:false,limit:1024,parameterLimit:2} ),async(req,res)=>{
    check(req.headers.origin===origin.origin,403);
    const {code,confirm}=req.body||{};
    check(confirm==='yes' && typeof code==='string' && /^[0-9a-f]{32}$/i.test(code));
    const removed=await query('DELETE FROM players WHERE recovery=? AND recoveryUntil>=?',[hash(code.toUpperCase()),now()]);
    res.status(removed.affectedRows?200:400).type('html').send(head+(removed.affectedRows?
      '<h1>Account deleted</h1><p>Your online progress and active sessions have been removed.</p>':
      '<h1>Code unavailable</h1><p>The recovery code is invalid, has expired or has already been used.</p><a href="/delete-account/">Try again</a>')+'</main></html>');
  });
  return router;
}
