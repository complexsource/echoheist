import {Router} from 'express';
import {query,check,now,transaction} from './db.mjs';

const valid=id=>typeof id==='string' && /^[A-F0-9]{16}$/.test(id);
const reasons=['alias','unsolicited','replay','conduct'];
export const blockedPair='((owner=? AND blocked=?) OR (owner=? AND blocked=?))';
export async function canInteract(q,a,b){
  check(!(await q('SELECT 1 FROM player_blocks WHERE '+blockedPair,[a,b,b,a])).length,403);
}
async function lockPlayers(q,a,b){
  check(valid(b) && b!==a);
  check((await q('SELECT id FROM players WHERE id IN (?,?) ORDER BY id FOR UPDATE',[a,b])).length===2,404);
}
export function safetyRoutes(){
  const r=Router();
  r.get('/blocks',async(req,res)=>{
    const page=Number(req.query.page??0);
    check(Number.isSafeInteger(page) && page>=0 && page<=250000);
    const rows=await query('SELECT blocked id FROM player_blocks WHERE owner=? ORDER BY created DESC,blocked LIMIT 5 OFFSET ?',[req.player,page*4]);
    res.json({rows:rows.slice(0,4),more:rows.length>4});
  });
  r.post('/block',async(req,res)=>{
    const a=req.player,b=req.body?.id,block=req.body?.blocked;
    check(typeof block==='boolean');
    await transaction(async q=>{
      await lockPlayers(q,a,b);
      if(!block){await q('DELETE FROM player_blocks WHERE owner=? AND blocked=?',[a,b]);return;}
      await q('INSERT IGNORE INTO player_blocks(owner,blocked,created) VALUES(?,?,?)',[a,b,now()]);
      await q('DELETE FROM arena_rooms WHERE (a=? AND b=?) OR (a=? AND b=?)',[a,b,b,a]);
      await q('DELETE FROM friend_duels WHERE (a=? AND b=?) OR (a=? AND b=?)',[a,b,b,a]);
      await q('DELETE FROM friends WHERE (a=? AND b=?) OR (a=? AND b=?)',[a,b,b,a]);
      await q('DELETE FROM challenges WHERE (sender=? AND recipient=?) OR (sender=? AND recipient=?)',[a,b,b,a]);
    });
    res.sendStatus(204);
  });
  r.post('/report',async(req,res)=>{
    const a=req.player,b=req.body?.id,category=req.body?.category;
    check(reasons.includes(category));
    await transaction(async q=>{
      await lockPlayers(q,a,b);
      // No free-form text, files, contact details or raw session credentials.
      const prior=await q('SELECT subject,category FROM player_reports WHERE reporter=? AND submitted>=?',[a,now()-86400]);
      if(prior.some(row=>row.subject===b && row.category===category))return;
      check(prior.length<10,429);
      await q('INSERT INTO player_reports(reporter,subject,category,submitted) VALUES(?,?,?,?)',[a,b,category,now()]);
    });
    res.sendStatus(204);
  });
  return r;
}
export async function resolveReport(body,operator){
  const {ticket,decision,status}=body||{};
  check(Number.isSafeInteger(ticket)&&ticket>=1 && ['dismissed','actioned'].includes(status));
  check(typeof decision==='string'&&decision.trim().length>=8&&decision.length<=140);
  const update=await query("UPDATE player_reports SET status=?,decision=?,reviewed=?,reviewer=? WHERE ticket=? AND status='open'",
    [status,decision.trim(),now(),operator,ticket]);
  check(update.affectedRows===1,409);
}
