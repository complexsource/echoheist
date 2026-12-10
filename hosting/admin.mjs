import { Router, json } from 'express';
import { timingSafeEqual } from 'node:crypto';
import { check, now, today, hash, key, query, transaction } from './db.mjs';
import { board } from './competition.mjs';

export function admin(rules,origin,limit) {
  const api=Router(),secure=origin.protocol==='https:';
  const cookie=secure?'__Host-echoAdmin':'echoAdmin';
  const fingerprint=process.env.ADMIN_KEY_HASH||'';
  const ttl=4*3600;
  api.use((req,res,next)=>{
    res.set({'Content-Security-Policy':"default-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'",
      'X-Robots-Tag':'noindex, nofollow'});
    check(/^[A-F0-9]{64}$/.test(fingerprint),404);
    next();
  });
  api.use('/data',limit(120),json({limit:2048,inflate:false}),(req,res,next)=>{
    if(req.method!=='GET'){
      check(req.headers.origin===origin.origin && req.get('X-Echo-Admin')==='1',403);
    }
    next();
  });
  api.post('/data/login',limit(8),async(req,res)=>{
    const secret=req.body?.key;
    check(typeof secret==='string'&&secret.length>=32&&timingSafeEqual(Buffer.from(hash(secret)),Buffer.from(fingerprint)),401);
    const token=key();
    await query('INSERT INTO admin_sessions(hash,fingerprint,expires) VALUES(?,?,?)',[hash(token),fingerprint,now()+ttl]);
    res.cookie(cookie,token,{httpOnly:true,sameSite:'strict',secure,path:'/',maxAge:ttl*1000}).sendStatus(204);
  });
  api.use('/data',async(req,res,next)=>{
    const value=(req.get('cookie')||'').split(/;\s*/).find(v=>v.startsWith(cookie+'='))?.slice(cookie.length+1);
    check(value&&/^[A-F0-9]{64}$/.test(value),401);
    req.sessionHash=hash(value);
    check((await query('SELECT 1 FROM admin_sessions WHERE hash=? AND expires>? AND fingerprint=?',[req.sessionHash,now(),fingerprint])).length,401);
    next();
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
      (SELECT COUNT(*) FROM scores WHERE fast=0 AND version=?) records`,[date,rules.Version()]);
    const activity=await query(`SELECT day,COUNT(DISTINCT id) runners,COUNT(*) wins FROM wins
      WHERE day BETWEEN ? AND ? GROUP BY day ORDER BY day`,[day-6,day]);
    const vaults=await query('SELECT level,COUNT(DISTINCT id) runners FROM wins WHERE day BETWEEN ? AND ? GROUP BY level ORDER BY level',[day-6,day]);
    res.json({...stats,...social,day,activity,vaults,daily:rules.Daily(day),weekly:[0,1,2].map(i=>rules.Weekly(week,i)),date,
      version:rules.Version(),region:origin.hostname});
  });
  api.get('/data/players',async(req,res)=>{
    const term=String(req.query.q||'').trim().slice(0,32),offset=Number(req.query.offset||0);
    check(Number.isSafeInteger(offset)&&offset>=0&&offset<=1000000);
    const condition=term?'WHERE LOCATE(UPPER(?),UPPER(p.name))>0 OR LOCATE(UPPER(?),p.id)>0':'';
    const rows=await query(`SELECT p.id,p.name,p.avatar,p.rev,p.lastSeen,p.streak,p.hidden,
      (SELECT COUNT(*) FROM scores s WHERE s.id=p.id AND fast=0 AND version=?) records
      FROM players p ${condition} ORDER BY p.lastSeen DESC,p.id LIMIT 21 OFFSET ${offset}`,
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
      await q('INSERT INTO moderation(player,atTime,hidden,reason) VALUES(?,?,?,?)',[id,now(),Number(hidden),reason.trim()]);
    });
    res.sendStatus(204);
  });
  api.get('/data/audit',async(req,res)=>{
    const rows=await query(`SELECT seq,player,atTime,m.hidden,reason,p.name FROM moderation m
      LEFT JOIN players p ON m.player=p.id ORDER BY seq DESC LIMIT 100`);
    res.json({rows});
  });
  api.use('/data',(req,res)=>res.sendStatus(404));
  return api;
}
