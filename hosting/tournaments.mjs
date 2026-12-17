import {levelCount} from './catalogue.mjs';
import {Router} from 'express';
import {check,now,query,transaction} from './db.mjs';
import {notice} from './sharing.mjs';
import {credit} from './rewards.mjs';

const number=(n,a,b)=>Number.isSafeInteger(n)&&n>=a&&n<=b;
const slug=s=>typeof s==='string'&&/^[a-z][a-z0-9-]{2,39}$/.test(s);
const plain=(s,min,max)=>typeof s==='string'&&s.trim().length>=min&&s.length<=max&&!/[<>\p{Cc}]/u.test(s);
const internal={sql:'1',args:[]};
const ranked="p.hidden=0 AND NOT EXISTS(SELECT 1 FROM player_control c WHERE c.player=p.id AND c.suspended=1) AND EXISTS(SELECT 1 FROM player_sharing h WHERE h.id=p.id AND h.notice=? AND h.rankings=1) AND EXISTS(SELECT 1 FROM providers g WHERE g.id=p.id AND g.provider='Google')";
const metadata='id,title,starts,ends,level,mode,version,coins,status,revision';
async function list(q){
  return q('SELECT '+metadata+',(SELECT channel FROM tournament_layouts WHERE event_id=tournaments.id) variant,(SELECT revision FROM tournament_layouts WHERE event_id=tournaments.id) layoutRevision FROM tournaments WHERE ends>? OR status IN (\'draft\',\'open\') ORDER BY starts DESC,id LIMIT 100',[now()-90*86400]);
}
export async function tournamentDesk(id,rules){
  if(id)check(slug(id));
  return {events:await list(query),entries:id?await query(`SELECT e.player,COALESCE(r.username,p.name) name,joined,points,ms,place,excluded,appeal,decision
    FROM tournament_entries e JOIN players p ON p.id=e.player LEFT JOIN player_registration r ON r.player_id=p.id WHERE event_id=? ORDER BY points DESC,ms,e.player`,[id]):[],
    layouts:await query("SELECT c.id,c.live revision FROM content_channels c JOIN content_revisions r ON r.channel=c.id AND r.revision=c.live WHERE JSON_EXTRACT(r.payload,'$.layout') IS NOT NULL ORDER BY c.id"),
    history:await query('SELECT event_id,action,at_time,actor,reason FROM tournament_history '+(id?'WHERE event_id=? ':'')+'ORDER BY seq DESC LIMIT 50',id?[id]:[]),version:rules.Version()};
}
async function rank(q,id,audience=internal,viewer=''){
  return q(`SELECT e.player,COALESCE(r.username,p.name) name,e.points,e.ms,e.place FROM tournament_entries e JOIN players p ON p.id=e.player
    LEFT JOIN player_registration r ON r.player_id=p.id WHERE e.event_id=? AND e.excluded=0 AND e.points IS NOT NULL AND ${ranked} AND ${audience.sql}
    AND NOT EXISTS(SELECT 1 FROM player_blocks b WHERE (b.owner=? AND b.blocked=p.id) OR (b.owner=p.id AND b.blocked=?))
    ORDER BY e.points DESC,e.ms,e.player`,[id,notice,...audience.args,viewer,viewer]);
}
export async function tournamentAction(body,actor,rules,audience){
  const {id,action,revision,reason}=body||{};
  check(slug(id)&&plain(reason,3,140)&&number(revision,0,1000000));
  await transaction(async q=>{
    await q('INSERT INTO content_lock(id) VALUES(2) ON DUPLICATE KEY UPDATE id=VALUES(id)');
    const [old]=await q('SELECT * FROM tournaments WHERE id=? FOR UPDATE',[id]);
    check((old?.revision||0)===revision,409);
    if(action==='draft'){
      const {title,starts,ends,level,mode,coins}=body;
      check(!old || old.status==='draft',409);
      check(plain(title,2,52)&&number(starts,0,4102444800)&&number(ends,Math.max(starts+60,now()+1),starts+31*86400)&&
        number(level,1,levelCount)&&number(mode,0,2)&&number(coins,0,10000),422);
      await q(`INSERT INTO tournaments(id,title,starts,ends,level,mode,version,coins,status,revision) VALUES(?,?,?,?,?,?,?,?,'draft',1)
        ON DUPLICATE KEY UPDATE title=VALUES(title),starts=VALUES(starts),ends=VALUES(ends),level=VALUES(level),mode=VALUES(mode),coins=VALUES(coins),revision=revision+1`,
        [id,title.trim(),starts,ends,level,mode,rules.Version(),coins]);
      await q('DELETE FROM tournament_layouts WHERE event_id=?',[id]);
      if(body.variant){
        check(slug(body.variant)&&number(body.layoutRevision,1,1000000),422);
        const [content]=await q('SELECT r.payload FROM content_channels c JOIN content_revisions r ON r.channel=c.id AND r.revision=c.live WHERE c.id=? AND c.live=?',[body.variant,body.layoutRevision]);
        check(content,409);const p=JSON.parse(content.payload);
        check(p.layout && p.platform==='all' && p.level===level && mode===1 && p.rules===rules.Version(),422);
        await q('INSERT INTO tournament_layouts(event_id,channel,revision,layout) VALUES(?,?,?,?)',[id,body.variant,body.layoutRevision,JSON.stringify(p.layout)]);
      }
    }else{
      check(old,404);
      if(action==='publish'){
        check(old.status==='draft' && old.version===rules.Version() && old.ends>now(),409);
        const overlap=await q("SELECT id FROM tournaments WHERE status='open' AND level=? AND mode=? AND version=? AND starts<? AND ends>? LIMIT 1",[old.level,old.mode,old.version,old.ends,old.starts]);
        check(!overlap.length,409);
        await q("UPDATE tournaments SET status='open' WHERE id=?",[id]);
      }else if(action==='cancel'){
        check(['open','draft'].includes(old.status),409);
        await q("UPDATE tournaments SET status='cancelled' WHERE id=?",[id]);
      }else if(action==='review'){
        check(old.status==='open' && typeof body.exclude==='boolean' && /^[A-F0-9]{16}$/.test(body.player),409);
        const r=await q('UPDATE tournament_entries SET excluded=?,decision=? WHERE player=? AND event_id=?',[Number(body.exclude),reason,body.player,id]);check(r.affectedRows===1,404);
      }else if(action==='settle'){
        check(old.status==='open' && now()>=old.ends+86400,409);
        const unresolved=await q('SELECT player FROM tournament_entries WHERE event_id=? AND appeal IS NOT NULL AND decision IS NULL LIMIT 1',[id]);check(!unresolved.length,409);
        const rows=await rank(q,id,audience);
        for(let i=0;i<rows.length;i++)await q('UPDATE tournament_entries SET place=? WHERE event_id=? AND player=?',[i+1,id,rows[i].player]);
        if(rows.length && old.coins){
          await q('SELECT id FROM players WHERE id=? FOR UPDATE',[rows[0].player]);
          await credit(q,rows[0].player,'tournament-'+id,old.coins,'tournament',id,'game');
        }
        await q("UPDATE tournaments SET status='final' WHERE id=?",[id]);
      }else check(false);
      await q('UPDATE tournaments SET revision=revision+1 WHERE id=?',[id]);
    }
    await q('INSERT INTO tournament_history(event_id,action,at_time,actor,reason) VALUES(?,?,?,?,?)',[id,action,now(),actor,reason.trim()]);
  });
}
export async function tournamentScore(q,player,level,mode,version,points,ms,tape){
  const time=now();
  const rows=await q(`SELECT e.event_id,e.points,e.ms FROM tournament_entries e JOIN tournaments t ON t.id=e.event_id
    WHERE e.player=? AND e.excluded=0 AND t.status='open' AND t.version=? AND t.level=? AND t.mode=? AND t.starts<=? AND t.ends>? AND NOT EXISTS(SELECT 1 FROM tournament_layouts l WHERE l.event_id=t.id) FOR UPDATE`,
    [player,version,level,mode,time,time]);
  for(const e of rows)if(e.points===null||points>e.points||points===e.points&&ms<e.ms)
    await q('UPDATE tournament_entries SET points=?,ms=?,tape=? WHERE event_id=? AND player=?',[points,ms,tape,e.event_id,player]);
}
export function tournamentRoutes(rules,limit){
  const r=Router();
  r.use('/tournaments',async(req,res,next)=>{
    check(req.tournamentAccess,403);
    check((await query('SELECT p.id FROM players p WHERE p.id=? AND '+ranked,[req.player,notice])).length,403);next();
  });
  r.get('/tournaments',async(req,res)=>{
    const all=await query(`SELECT t.*,e.joined,e.points,e.place,e.appeal,e.decision,l.channel variant,l.revision layoutRevision,l.layout FROM tournaments t LEFT JOIN tournament_layouts l ON l.event_id=t.id
      LEFT JOIN tournament_entries e ON e.event_id=t.id AND e.player=? WHERE t.status<>'draft' AND (t.status='open' OR e.player IS NOT NULL)
      AND t.ends>? ORDER BY t.starts DESC,t.id LIMIT 50`,[req.player,now()-90*86400]);
    const rows=all.filter(t=>!t.layout||JSON.parse(t.layout).format!==1||Number(req.query.build)>=26);
    const id=req.query.id;
    if(id)check(slug(id)&&rows.some(t=>t.id===id),404);
    const standings=id?(await rank(query,id,req.tournamentAudience,req.player)).slice(0,50):[];
    res.json({events:rows.map(t=>({...t,joined:!!t.joined,layout:t.layout?JSON.parse(t.layout):null})),standings,at:now()});
  });
  r.post('/tournaments/run',limit(12),async(req,res)=>{
    const {id,revision,tape}=req.body||{};check(slug(id)&&number(revision,1,1000000)&&typeof tape==='string'&&tape.length>0&&tape.length<=86400);
    const [t]=await query(`SELECT t.level,t.version,l.layout FROM tournaments t JOIN tournament_layouts l ON l.event_id=t.id
      JOIN tournament_entries e ON e.event_id=t.id WHERE t.id=? AND l.revision=? AND t.status='open' AND e.player=? AND e.excluded=0 AND t.starts<=? AND t.ends>?`,[id,revision,req.player,now(),now()]);
    check(t && t.version===rules.Version(),409);
    const verified=rules.FieldReplay(t.level,t.layout,tape,false);check(verified,422);
    const [score,duration,,,canonical]=verified.split('|'),points=Number(score),ms=Number(duration);
    await transaction(async q=>{
      const [open]=await q("SELECT ends FROM tournaments WHERE id=? AND status='open' FOR UPDATE",[id]);check(open?.ends>now(),409);
      const [entry]=await q('SELECT points,ms,excluded FROM tournament_entries WHERE event_id=? AND player=? FOR UPDATE',[id,req.player]);check(entry&&!entry.excluded,403);
      if(entry.points===null||points>entry.points||points===entry.points&&ms<entry.ms)await q('UPDATE tournament_entries SET points=?,ms=?,tape=? WHERE event_id=? AND player=?',[points,ms,canonical,id,req.player]);
    });res.json({points,ms});
  });
  r.post('/tournaments',async(req,res)=>{
    const {id,action,message}=req.body||{};check(slug(id));
    await transaction(async q=>{
      const [t]=await q('SELECT * FROM tournaments WHERE id=? FOR UPDATE',[id]);
      check(t?.status==='open',409);
      const [e]=await q('SELECT joined,appeal FROM tournament_entries WHERE event_id=? AND player=?',[id,req.player]);
      if(action==='enter'){
        check(now()>=t.starts && now()<t.ends,409);if(e)return;
        const [size]=await q('SELECT COUNT(*) n FROM tournament_entries WHERE event_id=?',[id]);check(size.n<128,409);
        await q('INSERT INTO tournament_entries(event_id,player,joined) VALUES(?,?,?)',[id,req.player,now()]);
      }else{
        check(action==='appeal'&&e&&now()<t.ends+86400&&plain(message,8,140),422);
        if(e.appeal===message.trim())return;
        check(!e.appeal,409);
        await q('UPDATE tournament_entries SET appeal=?,decision=NULL WHERE event_id=? AND player=?',[message.trim(),id,req.player]);
      }
    });res.sendStatus(204);
  });
  return r;
}
