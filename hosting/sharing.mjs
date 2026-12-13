import {Router} from 'express';
import {check,now,query,transaction} from './db.mjs';

// Optional sharing choices do not establish eligibility or guardian consent.
// A new material purpose requires a new notice and a fresh decision.
export const notice=1;

export async function readSharing(q,id){
  const [row]=await q('SELECT revision,notice,social,rankings FROM player_sharing WHERE id=?',[id]);
  return {revision:row?.revision||0,notice,social:row?.notice===notice&&!!row.social,
    rankings:row?.notice===notice&&!!row.rankings};
}

export async function setSharing(q,id,body){
  check((await q('SELECT id FROM players WHERE id=? FOR UPDATE',[id])).length,401);
  const prior=await readSharing(q,id);
  const withdraw=body===null;
  const {social,rankings}=withdraw?{social:false,rankings:false}:body||{};
  check(typeof social==='boolean' && typeof rankings==='boolean');
  if(!withdraw){
    check(Object.keys(body).every(k=>['revision','notice','social','rankings'].includes(k)));
    check(body.revision===prior.revision && body.notice===notice,409);
  }
  if(!social){
    await q('DELETE FROM arena_rooms WHERE a=? OR b=?',[id,id]);
    await q('DELETE FROM friend_duels WHERE a=? OR b=?',[id,id]);
    await q('DELETE FROM challenges WHERE sender=? OR recipient=?',[id,id]);
    await q('DELETE FROM friends WHERE a=? OR b=?',[id,id]);
  }
  if(prior.revision && prior.social===social && prior.rankings===rankings)return prior;
  const revision=prior.revision+1;
  const args=[id,revision,notice,Number(social),Number(rankings)];
  await q(`INSERT INTO player_sharing(id,revision,notice,social,rankings) VALUES(?,?,?,?,?)
    ON DUPLICATE KEY UPDATE revision=VALUES(revision),notice=VALUES(notice),social=VALUES(social),rankings=VALUES(rankings)`,args);
  await q('INSERT INTO sharing_history(id,revision,notice,social,rankings,changed_at) VALUES(?,?,?,?,?,?)',[...args,now()]);
  return {revision,notice,social,rankings};
}

export function sharingRoutes(){
  const r=Router();
  r.get('/privacy',async(req,res)=>res.json(await readSharing(query,req.player)));
  r.put('/privacy',async(req,res)=>{
    check(req.body && !Array.isArray(req.body));
    res.json(await transaction(q=>setSharing(q,req.player,req.body)));
  });
  r.delete('/privacy',async(req,res)=>{
    await transaction(q=>setSharing(q,req.player,null));
    res.sendStatus(204);
  });
  return r;
}

export async function requireSocial(q,a,b){
  const choices=await q(`SELECT sh.id FROM player_sharing sh LEFT JOIN player_control c ON c.player=sh.id
    WHERE sh.id IN (?,?) AND sh.notice=? AND sh.social=1 AND COALESCE(c.suspended,0)=0`,[a,b,notice]);
  check(choices.length===2,403);
}
