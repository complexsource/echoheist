import { Router, json } from 'express';
import {staff,verifyOperator} from './operators.mjs';
import {policy,changePolicy,effective,markets} from './launch.mjs';
import {resolveReport} from './safety.mjs';
import { check, now, today, hash, key, query, transaction } from './db.mjs';
import { board } from './competition.mjs';
import {tournamentDesk,tournamentAction} from './tournaments.mjs';
import {socialAudience} from './eligibility.mjs';
import {economyDesk,configureEconomy,adjustWallet,supportWallet} from './rewards.mjs';
import {contentDesk,editContent} from './content.mjs';
import {featureAvailability,gameplayReport,playerDetail} from './operations.mjs';
import {mailTestStatus,testMailDelivery} from './email.mjs';

export function admin(rules,origin,limit) {
  const api=Router(),secure=origin.protocol==='https:';
  const cookie=secure?'__Host-echoAdmin':'echoAdmin';
  let operators=[];
  try {operators=staff(origin);}
  catch {console.error('Admin access disabled. Check ECHO_OPERATORS in the private environment.');}
  const ttl=4*3600;
  api.use((req,res,next)=>{
    res.set({'Content-Security-Policy':"default-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'",
      'X-Robots-Tag':'noindex, nofollow'});
    check(operators.length,404);
    next();
  });
  api.use('/data',limit(120),json({limit:24576,inflate:false}),(req,res,next)=>{
    if(req.method!=='GET'){
      check(req.headers.origin===origin.origin && req.get('X-Echo-Admin')==='1',403);
    }
    next();
  });
  // Reveal only which inputs the sign-in screen requires, never an operator identifier.
  api.get('/data/login',(_req,res)=>res.json({mfaRequired:operators.every(o=>!!o.totpHex)}));
  api.post('/data/login',limit(8),async(req,res)=>{
    const {fingerprint,id,totpHex}=await verifyOperator(operators,req.body?.key,req.body?.code,now());
    const token=key(),method=!totpHex?'key':req.body.code.length===20?'recovery':'authenticator';
    await transaction(async q=>{
      await q('INSERT INTO admin_sessions(hash,fingerprint,expires) VALUES(?,?,?)',[hash(token),fingerprint,now()+ttl]);
      await q('INSERT INTO admin_activity(operator_id,action,occurred) VALUES(?,?,?)',[id,method,now()]);
    });
    res.cookie(cookie,token,{httpOnly:true,sameSite:'strict',secure,path:'/',maxAge:ttl*1000}).sendStatus(204);
  });
  api.use('/data',async(req,res,next)=>{
    const value=(req.get('cookie')||'').split(/;\s*/).find(v=>v.startsWith(cookie+'='))?.slice(cookie.length+1);
    check(value&&/^[A-F0-9]{64}$/.test(value),401);
    req.sessionHash=hash(value);
    const [session]=await query('SELECT fingerprint FROM admin_sessions WHERE hash=? AND expires>?',[req.sessionHash,now()]);
    const operator=operators.find(o=>o.fingerprint===session?.fingerprint);
    check(operator,401);
    req.operator=operator;
    const access={
      '/players':['support','moderator','security'], '/visibility':['moderator','security'],
      '/reports':['moderator','security'], '/resolve':['moderator','security'], '/audit':['security','moderator'],
      '/launch':['publisher','security'], '/mail-test':['security'],
      '/tournaments':['publisher','security','moderator'], '/economy':['publisher','security'], '/adjust-wallet':['security'], '/content':['publisher','security'], '/analytics':['analyst','publisher','security'], '/player':['support','moderator','security']
    };
    const route=req.path.replace(/\/+$/,'').toLowerCase();
    if(!['/overview','/board','/logout','/revoke'].includes(route)){
      check(Object.hasOwn(access,route) && access[route].some(r=>operator.roles.includes(r)),403);
    }
    next();
  });
  api.get('/data/tournaments',async(req,res)=>res.json(await tournamentDesk(req.query.id,rules)));
  api.post('/data/tournaments',async(req,res)=>{
    const allowed=req.body?.action==='review'?['moderator','security']:['publisher','security'];
    check(allowed.some(r=>req.operator.roles.includes(r)),403);
    const isolated=origin.hostname==='localhost'||origin.hostname==='127.0.0.1'||(origin.origin==='https://staging.echo.invalid'&&process.env.ECHO_ISOLATED_TEST==='1');
    const p=effective(await policy());
    const audience=isolated?{sql:'1',args:[]}:socialAudience({...p,rules:Object.fromEntries(Object.entries(p.rules).filter(([,v])=>v.events))});
    await tournamentAction(req.body,req.operator.id,rules,audience);res.sendStatus(204);
  });
  api.get('/data/economy',async(req,res)=>res.json(await economyDesk()));
  api.post('/data/economy',async(req,res)=>{await configureEconomy(req.body,req.operator.id);res.sendStatus(204)});
  api.post('/data/adjust-wallet',async(req,res)=>res.json(await adjustWallet(req.body,req.operator.id)));
  api.get('/data/content',async(req,res)=>res.json(await contentDesk(req.query.id)));
  api.post('/data/content',async(req,res)=>res.json(await editContent(req.body,req.operator.id)));
  api.get('/data/analytics',async(req,res)=>res.json(await gameplayReport(req.query)));
  api.get('/data/player',async(req,res)=>res.json({...await playerDetail(req.query.id),wallet:await supportWallet(req.query.id)}));
  api.get('/data/mail-test',async(req,res)=>{
    check(req.operator.totpHex,403);
    res.json(await mailTestStatus());
  });
  api.post('/data/mail-test',async(req,res)=>{
    check(req.operator.totpHex,403);
    const previous=req.body?.previous;
    check(req.body && Object.keys(req.body).length===1 && (previous===null || typeof previous==='string' && /^EH-MAIL-[A-F0-9]{10}$/.test(previous)));
    res.json(await testMailDelivery(req.operator.id,previous));
  });
  api.post('/data/revoke',async(req,res)=>{
    const {fingerprint,id}=req.operator;
    await transaction(async q=>{
      await q('DELETE FROM admin_sessions WHERE fingerprint=? AND hash<>?',[fingerprint,req.sessionHash]);
      await q('INSERT INTO admin_activity(operator_id,action,occurred) VALUES(?,?,?)',[id,'revocation',now()]);
    });
    res.sendStatus(204);
  });
  api.post('/data/logout',async(req,res)=>{
    await query('DELETE FROM admin_sessions WHERE hash=?',[req.sessionHash]);
    res.clearCookie(cookie,{httpOnly:true,sameSite:'strict',secure,path:'/'}).sendStatus(204);
  });
  api.get('/data/overview',async(req,res)=>{
    const day=today(),week=rules.Week(day),date=now();
    const [stats]=await query(`SELECT COUNT(*) players, COUNT(IF(lastSeen>=?,1,NULL)) active,
      COUNT(save) saves, COUNT(IF(hidden=1,1,NULL)) hidden FROM players`,[date-86400]);
    const [social]=await query(`SELECT (SELECT COUNT(*) FROM challenges WHERE expires>?) challenges,
      (SELECT COUNT(*) FROM friends WHERE confirmed=1) friendships,
      (SELECT COUNT(*) FROM scores WHERE fast=0 AND version=?) records,
      (SELECT COUNT(*) FROM scores WHERE fast=0 AND version<?) previousRecords`,[date,rules.Version(),rules.Version()]);
    const activity=await query(`SELECT day,COUNT(DISTINCT id) runners,COUNT(*) wins FROM wins
      WHERE day BETWEEN ? AND ? GROUP BY day ORDER BY day`,[day-6,day]);
    const vaults=await query('SELECT level,COUNT(DISTINCT id) runners FROM wins WHERE day BETWEEN ? AND ? GROUP BY level ORDER BY level',[day-6,day]);
    const access=await query('SELECT action,occurred FROM admin_activity WHERE operator_id=? ORDER BY seq DESC LIMIT 5',[req.operator.id]);
    res.json({...stats,...social,operator:{id:req.operator.id,roles:req.operator.roles,mfa:!!req.operator.totpHex,access},day,activity,vaults,daily:rules.Daily(day),weekly:[0,1,2].map(i=>rules.Weekly(week,i)),date,
      version:rules.Version(),region:origin.hostname,services:await featureAvailability()});
  });
  api.get('/data/launch',async(req,res)=>{
    const current=await policy();
    const history=await query('SELECT revision,changed_at,operator_id,reason FROM launch_history ORDER BY revision DESC LIMIT 25');
    res.json({markets,current,effective:effective(current),history});
  });
  api.post('/data/launch',async(req,res)=>{
    const current=await changePolicy(req.body,req.operator.id);
    res.json({current,effective:effective(current)});
  });
  api.get('/data/reports',async(req,res)=>{
    const rows=await query("SELECT ticket,subject,category,submitted,status,reviewed,reviewer,decision FROM player_reports ORDER BY status='open' DESC,submitted DESC LIMIT 100");
    res.json({rows});
  });
  api.post('/data/resolve',async(req,res)=>{
    await resolveReport(req.body,req.operator.id);
    res.sendStatus(204);
  });
  api.get('/data/players',async(req,res)=>{
    const term=String(req.query.q||'').trim().slice(0,32),offset=Number(req.query.offset||0);
    check(Number.isSafeInteger(offset)&&offset>=0&&offset<=1000000);
    const condition=term?'WHERE LOCATE(UPPER(?),UPPER(COALESCE(r.username,p.name)))>0 OR LOCATE(UPPER(?),p.id)>0':'';
    const rows=await query(`SELECT p.id,COALESCE(r.username,p.name) name,p.avatar,p.rev,p.lastSeen,p.streak,p.hidden,
      (SELECT COUNT(*) FROM scores s WHERE s.id=p.id AND fast=0 AND version=?) records
      FROM players p LEFT JOIN player_registration r ON r.player_id=p.id ${condition} ORDER BY p.lastSeen DESC,p.id LIMIT 21 OFFSET ${offset}`,
      [rules.Version(),...(term?[term,term]:[])]);
    res.json({more:rows.length>20,rows:rows.slice(0,20)});
  });
  api.get('/data/board',async(req,res)=>{
    const {kind,level,mode,sort}=req.query;
    res.json({rows:await board(rules,{kind,level,mode,sort})});
  });
  api.post('/data/visibility',async(req,res)=>{
    const {id,hidden,reason}=req.body||{};
    check(typeof id==='string'&&/^[0-9A-F]{16}$/.test(id)&&typeof hidden==='boolean'&&
      typeof reason==='string'&&reason.trim().length>=3&&reason.length<=140);
    await transaction(async q=>{
      const change=await q('UPDATE players SET hidden=? WHERE id=? AND hidden<>?',[Number(hidden),id,Number(hidden)]);
      check(change.affectedRows===1,409);
      const record=await q('INSERT INTO moderation(player,atTime,hidden,reason) VALUES(?,?,?,?)',[id,now(),Number(hidden),reason.trim()]);
      await q('INSERT INTO moderation_actors(seq,operator_id) VALUES(?,?)',[record.insertId,req.operator.id]);
    });
    res.sendStatus(204);
  });
  api.get('/data/audit',async(req,res)=>{
    const rows=await query(`SELECT m.seq,player,atTime,m.hidden,reason,p.name,a.operator_id FROM moderation m
      LEFT JOIN moderation_actors a ON a.seq=m.seq
      LEFT JOIN players p ON m.player=p.id ORDER BY m.seq DESC LIMIT 100`);
    res.json({rows});
  });
  api.use('/data',(req,res)=>res.sendStatus(404));
  return api;
}
