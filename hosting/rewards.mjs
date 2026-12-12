import {Router} from 'express';
import {check,now,query,transaction} from './db.mjs';
const validPlayer=id=>typeof id==='string'&&/^[0-9A-F]{16}$/.test(id);
const integer=(v,min,max)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const clean=(s,min,max)=>typeof s==='string'&&s.trim().length>=min&&s.length<=max&&!/[<>\p{Cc}]/u.test(s);
const validSku=s=>typeof s==='string'&&/^[a-z][a-z0-9-]{2,31}$/.test(s);
async function lock(q,id){check(validPlayer(id));check((await q('SELECT id FROM players WHERE id=? FOR UPDATE',[id])).length,404);}
async function balance(q,id){const [r]=await q('SELECT COALESCE(SUM(amount),0) n FROM coin_ledger WHERE player=?',[id]);return Number(r.n);}
// Callers serialize wallet mutations under the same player row lock as verified runs.
export async function credit(q,id,reference,amount,source,reason,actor){
  const [old]=await q('SELECT amount,source,reason FROM coin_ledger WHERE player=? AND reference=?',[id,reference]);
  if(old){check(old.amount===amount && old.source===source && old.reason===reason,409);return false;}
  if(amount<0)check(await balance(q,id)>=-amount,409);
  await q('INSERT INTO coin_ledger(player,reference,amount,source,reason,actor,at_time) VALUES(?,?,?,?,?,?,?)',
    [id,reference,amount,source,reason,actor,now()]);
  return true;
}
export async function verifiedRewards(q,id,level,cleanRun,echoUsed){
  const [rules]=await q('SELECT first_clear,clean_clear FROM reward_rules WHERE id=1');
  async function award(kind,amount){
    const reference=kind+'-'+level;
    // Keep the amount on the original receipt when a publisher changes future rewards.
    if((await q('SELECT seq FROM coin_ledger WHERE player=? AND reference=?',[id,reference])).length)return;
    await credit(q,id,reference,amount,kind,'Vault '+level,'game');
  }
  await award('first-clear',rules.first_clear);
  if(cleanRun)await award('clean-clear',rules.clean_clear);
  const timestamp=now(),day=Math.floor(timestamp/86400);
  // Hold the published revision until its first qualifying receipt commits. Concurrent
  // players can share this read while a publisher changing the rules must wait.
  const briefs=await q(`SELECT c.id,r.payload FROM content_channels c JOIN content_revisions r ON r.channel=c.id AND r.revision=c.live WHERE JSON_UNQUOTE(JSON_EXTRACT(r.payload,'$.kind'))='mission' LOCK IN SHARE MODE`);
  for(const row of briefs){
    const m=JSON.parse(row.payload);
    if(timestamp<m.start||timestamp>=m.end||level!==m.level||m.goal==='clean'&&!cleanRun||m.goal==='echo'&&!echoUsed)continue;
    const progress=await q('INSERT IGNORE INTO mission_days(channel,player,play_day) VALUES(?,?,?)',[row.id,id,day]);
    if(!progress.affectedRows)continue;
    const [total]=await q('SELECT COUNT(*) n FROM mission_days WHERE channel=? AND player=?',[row.id,id]);
    if(total.n===m.days)await credit(q,id,'mission-'+row.id,m.coins,'mission',row.id,'game');
  }
}
async function wallet(q,id){
  const rows=await q(`SELECT r.sku,r.title,r.price,r.active,(t.player IS NOT NULL) owned,COALESCE(t.equipped,0) equipped
    FROM field_rewards r LEFT JOIN player_titles t ON t.player=? AND t.sku=r.sku WHERE r.active=1 OR t.player IS NOT NULL ORDER BY r.price,r.sku`,[id]);
  const receipts=await q('SELECT seq,amount,source,at_time FROM coin_ledger WHERE player=? ORDER BY seq DESC LIMIT 20',[id]);
  return {balance:await balance(q,id),items:rows.map(r=>({...r,owned:!!r.owned,equipped:!!r.equipped})),receipts};
}
export function rewardRoutes(){
  const r=Router();
  r.get('/wallet',async(req,res)=>res.json(await transaction(q=>wallet(q,req.player))));
  r.post('/wallet',async(req,res)=>{
    const {sku,action,price}=req.body||{};check(validSku(sku) && ['redeem','equip'].includes(action));
    res.json(await transaction(async q=>{
      await lock(q,req.player);
      const [item]=await q('SELECT active,price FROM field_rewards WHERE sku=? FOR UPDATE',[sku]);check(item,404);
      const [owned]=await q('SELECT sku FROM player_titles WHERE player=? AND sku=?',[req.player,sku]);
      if(!owned){
        check(action==='redeem'&&item.active===1 && price===item.price,409);
        await credit(q,req.player,'title-'+sku,-item.price,'redemption',sku,'game');
        await q('INSERT INTO player_titles(player,sku,awarded) VALUES(?,?,?)',[req.player,sku,now()]);
      }
      await q('UPDATE player_titles SET equipped=(sku=?) WHERE player=?',[sku,req.player]);
      return wallet(q,req.player);
    }));
  });
  return r;
}
export async function economyDesk(){
  const [rules]=await query('SELECT first_clear,clean_clear,revision FROM reward_rules WHERE id=1');
  const items=await query('SELECT sku,title,price,active,revision FROM field_rewards ORDER BY sku');
  const flow=await query('SELECT source,COUNT(*) entries,SUM(amount) coins FROM coin_ledger WHERE at_time>=? GROUP BY source ORDER BY source',[now()-30*86400]);
  const log=await query('SELECT actor,subject,detail,at_time FROM reward_audit ORDER BY seq DESC LIMIT 40');
  const missions=await query('SELECT channel,COUNT(DISTINCT player) players,COUNT(*) qualifying_days FROM mission_days GROUP BY channel ORDER BY players DESC');
  return {rules,items,flow,log,missions};
}
export async function configureEconomy(body,actor){
  const {action,revision,reason}=body||{};check(integer(revision,0,10000000)&&clean(reason,3,140));
  return transaction(async q=>{
    let subject;
    if(action==='rules'){
      const {first,clean:cleanBonus}=body;check(integer(first,0,1000)&&integer(cleanBonus,0,1000),422);
      const r=await q('UPDATE reward_rules SET first_clear=?,clean_clear=?,revision=revision+1 WHERE id=1 AND revision=?',[first,cleanBonus,revision]);check(r.affectedRows===1,409);subject='clear awards';
    }else{
      const {sku,title,price,active}=body;check(action==='item'&&validSku(sku)&&clean(title,2,32)&&integer(price,1,10000)&&typeof active==='boolean',422);
      if(revision===0){
        const [n]=await q('SELECT COUNT(*) n FROM field_rewards');check(n.n<100,409);
        const r=await q('INSERT IGNORE INTO field_rewards(sku,title,price,active,revision) VALUES(?,?,?,?,1)',[sku,title.trim(),price,Number(active)]);check(r.affectedRows===1,409);
      }else{
        const r=await q('UPDATE field_rewards SET title=?,price=?,active=?,revision=revision+1 WHERE sku=? AND revision=?',[title.trim(),price,Number(active),sku,revision]);check(r.affectedRows===1,409);
      }
      subject=sku;
    }
    await q('INSERT INTO reward_audit(at_time,actor,subject,detail) VALUES(?,?,?,?)',[now(),actor,subject,reason.trim()]);
  });
}
export async function adjustWallet(body,actor){
  const {id,requestId,reason}=body||{};check(validPlayer(id)&&clean(reason,3,140)&&typeof requestId==='string'&&/^[a-f0-9]{32}$/.test(requestId));
  return transaction(async q=>{
    await lock(q,id);
    let amount=body.amount,ref='grant-'+requestId,source='support-credit';
    if(body.reverse!==undefined){
      check(integer(body.reverse,1,Number.MAX_SAFE_INTEGER));const [entry]=await q('SELECT amount,source FROM coin_ledger WHERE player=? AND seq=?',[id,body.reverse]);
      check(entry?.source==='support-credit',409);amount=-entry.amount;ref='reverse-'+body.reverse;source='reversal';
    }else check(integer(amount,1,10000),422);
    await credit(q,id,ref,amount,source,reason.trim(),actor);return wallet(q,id);
  });
}
export async function supportWallet(id){check(validPlayer(id));return transaction(q=>wallet(q,id));}
