import {levelCount} from './catalogue.mjs';
import { Router, json } from 'express';
import {staff,verifyOperator} from './operators.mjs';
import {policy,changePolicy,effective,markets} from './launch.mjs';
import {resolveReport} from './safety.mjs';
import { check, now, today, hash, key, query, transaction } from './db.mjs';
import { board } from './competition.mjs';
import {healthDesk} from './health.mjs';
import {arenaDesk,arenaPrize} from './arena.mjs';
import {tournamentDesk,tournamentAction} from './tournaments.mjs';
import {socialAudience,testPolicy} from './eligibility.mjs';
import {economyDesk,configureEconomy,adjustWallet,supportWallet} from './rewards.mjs';
import {contentDesk,editContent} from './content.mjs';
import {featureAvailability,gameplayReport,playerDetail,playerHistory} from './operations.mjs';
import {accountActivity,changePlayer,directory,privateIdentity} from './player-admin.mjs';
import {mailTestStatus,testMailDelivery} from './email.mjs';

export function admin(rules,origin,limit,providers) {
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
      '/arena':['security','publisher','support','moderator','analyst'],'/arena-prize':['security','publisher'],
      '/players':['support','moderator','security'], '/visibility':['moderator','security'],
      '/player-identity':['security'], '/player-change':['security'], '/player-history':['support','moderator','security'],
      '/reports':['moderator','security'], '/resolve':['moderator','security'], '/audit':['security','moderator'],
      '/launch':['publisher','security'], '/mail-test':['security'],
      '/service-health':['analyst','security','publisher'], '/lock-sessions':['security'], '/layout':['publisher','security','analyst'], '/recording':['moderator','security'], '/tournaments':['publisher','security','moderator'], '/economy':['publisher','security'], '/adjust-wallet':['security'], '/content':['publisher','security'], '/analytics':['analyst','publisher','security'], '/player':['support','moderator','security']
    };
    const route=req.path.replace(/\/+$/,'').toLowerCase();
    if(!['/overview','/board','/logout','/revoke'].includes(route)){
      check(Object.hasOwn(access,route) && access[route].some(r=>operator.roles.includes(r)),403);
    }
    next();
  });
  api.get('/data/service-health',async(req,res)=>res.json(await healthDesk()));
  api.post('/data/lock-sessions',async(req,res)=>{
    const {id,reason}=req.body||{};
    check(typeof id==='string'&&/^[A-F0-9]{16}$/.test(id)&&typeof reason==='string'&&reason.trim().length>=8&&reason.length<=140);
    await transaction(async q=>{
      check((await q('SELECT id FROM players WHERE id=? FOR UPDATE',[id])).length,404);
      check((await q("SELECT id FROM providers WHERE id=? AND provider='Google'",[id])).length,409);
      await q('UPDATE players SET invite=NULL,inviteUntil=0,recovery=NULL,recoveryUntil=0 WHERE id=?',[id]);
      await q('DELETE FROM sessions WHERE id=?',[id]);
      await q('INSERT INTO support_actions(player,actor,reason,occurred) VALUES(?,?,?,?)',[id,req.operator.id,reason.trim(),now()]);
    });res.sendStatus(204);
  });
  api.get('/data/arena',async(req,res)=>res.json(await arenaDesk(req.query)));
  api.post('/data/arena-prize',async(req,res)=>{await arenaPrize(req.body,req.operator.id);res.sendStatus(204);});
  api.get('/data/tournaments',async(req,res)=>res.json(await tournamentDesk(req.query.id,rules)));
  api.post('/data/tournaments',async(req,res)=>{
    const allowed=req.body?.action==='review'?['moderator','security']:['publisher','security'];
    check(allowed.some(r=>req.operator.roles.includes(r)),403);
    const isolated=origin.hostname==='localhost'||origin.hostname==='127.0.0.1'||(origin.origin==='https://staging.echo.invalid'&&process.env.ECHO_ISOLATED_TEST==='1');
    const p=effective(await policy());
    const audience=isolated?{sql:'1',args:[]}:socialAudience(testPolicy||{...p,rules:Object.fromEntries(Object.entries(p.rules).filter(([,v])=>v.events))});
    await tournamentAction(req.body,req.operator.id,rules,audience);res.sendStatus(204);
  });
  api.get('/data/economy',async(req,res)=>res.json(await economyDesk()));
  api.post('/data/economy',async(req,res)=>{await configureEconomy(req.body,req.operator.id);res.sendStatus(204)});
  api.post('/data/adjust-wallet',async(req,res)=>res.json(await adjustWallet(req.body,req.operator.id)));
  api.post('/data/layout',limit(20),async(req,res)=>{
    const {level,layout={edits:[]},proof='',trace=false}=req.body||{};
    check(Number.isInteger(level)&&level>=1&&level<=levelCount && typeof proof==='string'&&proof.length<=12000 && typeof trace==='boolean');
    const encoded=JSON.stringify(layout);check(encoded.length<=8192 && Array.isArray(layout?.edits));
    const map=rules.Geometry(level,encoded);check(map,422);
    const run=trace?rules.FieldReplay(level,encoded,proof,true):'';
    res.json({map:JSON.parse(map),run:run?JSON.parse(run):null,version:rules.Version()});
  });
  api.get('/data/recording',limit(20),async(req,res)=>{
    const {id,player}=req.query;
    check(typeof id==='string' && /^[a-z][a-z0-9-]{2,39}$/.test(id) && typeof player==='string' && /^[A-F0-9]{16}$/.test(player));
    const [e]=await query('SELECT t.level,t.mode,t.version,e.points,e.ms,e.tape,l.layout FROM tournaments t LEFT JOIN tournament_layouts l ON l.event_id=t.id JOIN tournament_entries e ON e.event_id=t.id WHERE t.id=? AND e.player=?',[id,player]);
    check(e?.tape,404);check(e.version===rules.Version(),409);
    const run=e.layout?rules.FieldReplay(e.level,e.layout,e.tape,true):rules.Review(e.level,e.mode,e.tape);check(run,422);
    res.json({map:JSON.parse(rules.Geometry(e.level,e.layout||'{"edits":[]}')),run:JSON.parse(run),points:e.points,ms:e.ms,version:e.version});
  });
  api.get('/data/content',async(req,res)=>res.json(await contentDesk(req.query.id)));
  api.post('/data/content',async(req,res)=>res.json(await editContent(req.body,req.operator.id,rules)));
  api.get('/data/analytics',async(req,res)=>res.json(await gameplayReport(req.query)));
  api.get('/data/player',async(req,res)=>{
    const detail=await playerDetail(req.query.id);
    res.json({...detail,...await accountActivity(req.query.id,rules.Version()),wallet:await supportWallet(req.query.id)});
  });
  api.post('/data/player-identity',limit(30),async(req,res)=>res.json(await privateIdentity(req.body?.id,req.operator.id)));
  api.get('/data/player-history',async(req,res)=>res.json(await playerHistory(req.query.id,req.query.cursor)));
  api.post('/data/player-change',limit(30),async(req,res)=>{
    if(['enroll','revoke'].includes(req.body?.action))check(req.operator.totpHex,403);
    await changePlayer(req.body,req.operator.id);res.sendStatus(204);
  });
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
      version:rules.Version(),region:origin.hostname,services:await featureAvailability(providers)});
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
    res.json(await directory(req.query,rules.Version()));
  });
  api.get('/data/board',async(req,res)=>{
    const {kind,level,mode,sort}=req.query;
    const current=rules.Version(),version=Number(req.query.version||current);
    check(Number.isInteger(version)&&version>=1&&version<=current);
    const versions=await query('SELECT DISTINCT version FROM scores ORDER BY version DESC LIMIT 30');
    res.json({rows:await board(rules,{kind,level,mode,sort},undefined,undefined,version),versions:[...new Set([current,...versions.map(r=>r.version)])],version});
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
    if(req.query.area){
      const security=req.operator.roles.includes('security'),sources={
        moderation:"SELECT m.atTime at_time,'Moderation' area,COALESCE(a.operator_id,'Legacy') actor,COALESCE(m.player,'Removed') subject,IF(m.hidden=1,'Hidden','Restored') action,m.reason detail FROM moderation m LEFT JOIN moderation_actors a ON m.seq=a.seq",
        content:"SELECT changed at_time,'Content' area,editor actor,channel subject,action,reason detail FROM content_actions",
        tournaments:"SELECT at_time,'Tournaments' area,actor,event_id subject,action,reason detail FROM tournament_history",
        economy:["SELECT at_time,'Rewards' area,actor,subject,'Configuration' action,detail FROM reward_audit","SELECT at_time,'Rewards' area,actor,player subject,source action,reason detail FROM coin_ledger WHERE source IN ('support-credit','reversal')"],
        support:["SELECT occurred at_time,'Accounts' area,actor,COALESCE(player,'Removed') subject,'Sign-out' action,reason detail FROM support_actions",
          "SELECT occurred at_time,'Accounts' area,actor,COALESCE(player,'Removed') subject,action,reason detail FROM player_account_audit"],
        policy:"SELECT changed_at at_time,'Launch' area,operator_id actor,CAST(revision AS CHAR) subject,'Policy update' action,reason detail FROM launch_history",
        access:"SELECT occurred at_time,'Admin' area,operator_id actor,operator_id subject,action,'' detail FROM admin_activity"
      };
      const available=security?Object.keys(sources):['moderation','tournaments'];
      const selected=req.query.area==='all'?available:[req.query.area];
      check(selected.every(k=>available.includes(k)),403);
      // Convert independent legacy database collations at the union boundary.
      const columns=['area','actor','subject','action','detail'].map(col=>'CONVERT('+col+' USING utf8mb4) COLLATE utf8mb4_bin '+col).join(',');
      const sql=selected.flatMap(k=>sources[k]).map(source=>'SELECT at_time,'+columns+' FROM ('+source+') q').join(' UNION ALL ');
      const rows=await query('SELECT * FROM ('+sql+') u ORDER BY at_time DESC,area,actor,subject LIMIT 100');
      return res.json({rows,available});
    }
    const rows=await query(`SELECT m.seq,player,atTime,m.hidden,reason,p.name,a.operator_id FROM moderation m
      LEFT JOIN moderation_actors a ON a.seq=m.seq
      LEFT JOIN players p ON m.player=p.id ORDER BY m.seq DESC LIMIT 100`);
    res.json({rows});
  });
  api.use('/data',(req,res)=>res.sendStatus(404));
  return api;
}
