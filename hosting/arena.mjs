import {levelCount} from './catalogue.mjs';
import {Router} from 'express';
import {check,key,now,query,readReport,transaction} from './db.mjs';
import {notice,readSharing,requireSocial} from './sharing.mjs';
import {canInteract} from './safety.mjs';
import {credit} from './rewards.mjs';

const valid=id=>typeof id==='string'&&/^[A-F0-9]{16}$/.test(id);
const number=(n,max)=>Number.isSafeInteger(n)&&n>=0&&n<=max;
const timeLimit=240000,frames=14400,disconnect=15000;
const aggregate=`COUNT(*) games,COUNT(CASE WHEN outcome='win' THEN 1 END) wins,
  COUNT(CASE WHEN outcome='loss' THEN 1 END) losses,COUNT(CASE WHEN outcome='draw' THEN 1 END) draws`;
const handle='COALESCE(r.username,p.name)';
const aliases='LEFT JOIN player_registration r ON r.player_id=p.id';
const columns=`m.room,m.level,m.points,m.other_points other,m.crystals,m.other_crystals oppCrystals,
  m.ms,m.coins,m.outcome,m.reason,m.finished AS \`at\``;
const audience=req=>req.tournamentAudience||{sql:'1',args:[]};

async function history(req){
  const id=req.player,offset=Number(req.query.offset||0),scope=audience(req);
  check(number(offset,10000000)&&offset%4===0);
  check(req.tournamentAccess&&(await readSharing(query,id)).social,403);
  const visible=`p.hidden=0 AND ${scope.sql}
    AND EXISTS (SELECT 1 FROM player_sharing sh WHERE sh.id=p.id AND sh.notice=? AND sh.social=1)
    AND NOT EXISTS (SELECT 1 FROM player_control c WHERE c.player=p.id AND c.suspended=1)
    AND NOT EXISTS (SELECT 1 FROM player_blocks x WHERE (x.owner=? AND x.blocked=p.id) OR (x.owner=p.id AND x.blocked=?))`;
  const visibility=[...scope.args,notice,id,id];
  const [stats]=await query(`SELECT ${aggregate} FROM arena_matches WHERE player=?`,[id]);
  const [{prize}]=await query('SELECT prize FROM arena_rules WHERE id=1');
  const rows=await query(`SELECT ${columns},p.id,COALESCE(${handle},'Private player') name
    FROM arena_matches m LEFT JOIN players p ON p.id=m.rival AND ${visible} ${aliases}
    WHERE m.player=? ORDER BY m.finished DESC,m.room DESC LIMIT 5 OFFSET ${offset}`,[...visibility,id]);
  const leaders=await query(`SELECT ${handle} name,p.id,${aggregate} FROM arena_matches m
    JOIN players p ON p.id=m.player ${aliases} WHERE ${visible}
    AND EXISTS (SELECT 1 FROM player_sharing sh WHERE sh.id=p.id AND sh.rankings=1)
    GROUP BY p.id,p.name,r.username ORDER BY wins DESC,losses,draws DESC,p.id LIMIT 5 OFFSET ${offset}`,visibility);
  return {...stats,prize,rows:rows.slice(0,4),more:rows.length>4,leaders:leaders.slice(0,4),moreRanks:leaders.length>4};
}
function append(data,offset,delta,elapsed){
  check(number(offset,frames)&&offset*4<=data.length,409);
  check(typeof delta==='string'&&delta.length<=76800);
  if(!delta)return data;
  const bytes=Buffer.from(delta,'base64');
  check(bytes.toString('base64')===delta && bytes.length%4===0);
  const end=offset*4+bytes.length;
  check(end<=frames*4&&elapsed>=-150&&end/4*1000/60<=elapsed+250,422);
  for(let i=0;i<bytes.length;i+=4)check(bytes[i]!==255&&bytes[i+1]!==255&&bytes[i+2]<=15&&bytes[i+3]===0,422);
  // Retry after a lost acknowledgement can repeat an identical prefix only.
  const overlap=Math.min(data.length-offset*4,bytes.length);
  check(bytes.subarray(0,overlap).equals(data.subarray(offset*4,offset*4+overlap)),409);
  return overlap===bytes.length?data:Buffer.concat([data,bytes.subarray(overlap)]);
}
function replay(rules,m,side){
  const result=rules.Arena(m.level,m[side+'_data'].toString('base64'));
  if(!result)return null;
  const [points,crystals,state]=result.split('|').map(Number);
  return {points,crystals,state};
}
async function saved(q,id,rival,room){
  const [result]=await q(`SELECT ${columns},p.id,${handle} name FROM arena_matches m
    JOIN players p ON p.id=m.rival ${aliases} WHERE m.room=? AND m.player=? AND m.rival=?`,[room,id,rival]);
  return result;
}
async function settle(q,rules,m,side,action,stamp){
  const peer=side==='a'?'b':'a',elapsed=stamp-m.starts;
  const run={a:replay(rules,m,'a'),b:replay(rules,m,'b')};
  let winner=null,reason;
  if(elapsed>=timeLimit){
    const gap=(run.a?.points??0)-(run.b?.points??0);
    winner=gap===0?null:gap>0?'a':'b';reason='Time limit';
  }else if(action==='finish'){
    check(run[side]?.state===1||run[side]?.state===2,422);
    winner=run[side].state===1?side:peer;
    reason=winner===side?'First escape':'Out of lives';
  }else if(action==='leave'){
    winner=peer;reason='Forfeit';
  }else{
    winner=side;reason='Disconnect';
  }
  const finished=Math.floor(stamp/1000);
  let coins=0;
  if(reason==='First escape' && run[peer] && m[peer+'_data'].length && stamp-m[peer+'_seen']<disconnect){
    const [{prize}]=await q('SELECT prize FROM arena_rules WHERE id=1');
    const ref='arena-'+Math.floor(finished/86400);
    if(prize>0&&!(await q('SELECT 1 FROM coin_ledger WHERE player=? AND reference=?',[m[winner],ref])).length){
      await credit(q,m[winner],ref,prize,'arena','Daily escape win','game');coins=prize;
    }
  }
  // The twin receipts and wallet mutation commit together. Erasing a player
  // drops their receipt and detaches the ID from the surviving receipt.
  for(const [i,j] of [['a','b'],['b','a']]){
    await q(`INSERT INTO arena_matches(room,player,rival,level,version,points,other_points,crystals,
      other_crystals,ms,coins,outcome,reason,finished) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)`,
      [m.room,m[i],m[j],m.level,m.version,run[i]?.points??0,run[j]?.points??0,run[i]?.crystals??0,
        run[j]?.crystals??0,Math.min(timeLimit,elapsed),winner===i?coins:0,!winner?'draw':winner===i?'win':'loss',reason,finished]);
  }
  await q('DELETE FROM arena_rooms WHERE room=?',[m.room]);
  return {room:m.room,result:await saved(q,m[side],m[peer],m.room)};
}

async function play(req,rules){
  const id=req.player,{id:other,action,room,level,offset=0,cursor=0,delta=''}=req.body||{};
  check(req.tournamentAccess,403);
  check(valid(other)&&id!==other&&number(level,levelCount)&&level>0&&['join','poll','finish','leave'].includes(action));
  check(number(cursor,frames)&&(action==='join'?(!room&&!delta&&!cursor&&!offset):valid(room)));
  const [a,b]=[id,other].sort(),side=id===a?'a':'b',peer=id===a?'b':'a',scope=audience(req);
  return transaction(async q=>{
    // Acquire player locks in the same order as friend, block and wallet changes.
    check((await q('SELECT id FROM players WHERE id IN (?,?) ORDER BY id FOR UPDATE',[a,b])).length===2,403);
    await canInteract(q,id,other);
    await requireSocial(q,id,other);
    check((await q(`SELECT 1 FROM players p WHERE p.id=? AND ${scope.sql}`,[other,...scope.args])).length,403);
    check((await q(`SELECT 1 FROM friends WHERE confirmed=1 AND ((a=? AND b=?) OR (a=? AND b=?))`,[a,b,b,a])).length,403);
    let [m]=await q('SELECT * FROM arena_rooms WHERE a=? AND b=? FOR UPDATE',[a,b]);
    const stamp=Date.now(),version=rules.Version();
    if(action!=='join' && m?.room!==room){
      const result=await saved(q,id,other,room);
      check(result && level===result.level,409);
      return {room,result};
    }
    if(action==='join' && (!m||m.expires<=now()||m.version!==version)){
      await q('DELETE FROM arena_rooms WHERE a=? AND b=?',[a,b]);
      const [open]=await q(`SELECT COUNT(*) n FROM arena_rooms WHERE expires>? AND (host=? OR
        (starts>0 AND (a IN (?,?) OR b IN (?,?))))`,[now(),id,a,b,a,b]);
      check(!open.n,409);
      m={a,b,level,version,room:key(8),host:id,starts:0,expires:now()+45,a_seen:stamp,b_seen:stamp,
        a_data:Buffer.alloc(0),b_data:Buffer.alloc(0)};
      await q(`INSERT INTO arena_rooms(a,b,level,version,room,host,expires,a_seen,b_seen,a_data,b_data)
        VALUES(?,?,?,?,?,?,?,?,?,?,?)`,[a,b,level,version,m.room,id,m.expires,stamp,stamp,m.a_data,m.b_data]);
    }
    check(m && m.expires>now()&&level===m.level&&version===m.version,409);
    if(action==='join')check(!m.starts||stamp<m.starts,409);
    if(action==='join' && !m.starts && m.host!==id){
      check(stamp-m[peer+'_seen']<disconnect,409);
      // Both already hold their player locks, so no other lobby can start concurrently.
      await q('DELETE FROM arena_rooms WHERE room<>? AND starts=0 AND (a IN (?,?) OR b IN (?,?))',[m.room,a,b,a,b]);
      m.starts=stamp+6000;m.expires=now()+306;
      await q('UPDATE arena_rooms SET starts=?,expires=? WHERE room=?',[m.starts,m.expires,m.room]);
    }
    if(action==='leave' && (!m.starts||stamp<m.starts)){
      await q('DELETE FROM arena_rooms WHERE room=?',[m.room]);return {room:m.room};
    }
    check(m.starts||(!delta&&action!=='finish'),409);
    const elapsed=stamp-m.starts;
    if(action==='finish')check(elapsed>=0,422);
    const rival=m[peer+'_data'],mine=m[side+'_data'];
    check(cursor*4<=rival.length,409);
    if(m.starts && elapsed>=0 && stamp-m[side+'_seen']>disconnect && stamp-m[peer+'_seen']>disconnect){
      // Two abandoned clients cannot earn a win by resuming a stale room.
      await q('DELETE FROM arena_rooms WHERE room=?',[m.room]);return null;
    }
    if(action!=='leave'&&m.starts&&elapsed<timeLimit)m[side+'_data']=append(mine,offset,delta,elapsed);
    if(m.starts && (elapsed>=timeLimit || action==='finish'|| action==='leave'||(elapsed>=0&&stamp-m[peer+'_seen']>disconnect))){
      return settle(q,rules,m,side,action,stamp);
    }
    const data=m[side+'_data'];
    if(data.length>mine.length){
      await q(`UPDATE arena_rooms SET ${side}_seen=?,${side}_data=CONCAT(${side}_data,?) WHERE room=?`,
        [stamp,data.subarray(mine.length),m.room]);
    }else await q(`UPDATE arena_rooms SET ${side}_seen=? WHERE room=?`,[stamp,m.room]);
    return {room:m.room,waiting:!m.starts,delay:Math.max(0,m.starts-stamp),remaining:m.expires-now(),
      offset:cursor,ack:data.length/4,delta:rival.subarray(cursor*4).toString('base64')};
  });
}
export function arenaRoutes(rules){
  const api=Router();
  api.post('/duel/play',async(req,res)=>{
    const state=await play(req,rules);
    check(state,409);res.json(state);
  });
  api.get('/duel/history',async(req,res)=>res.json(await history(req)));
  return api;
}

export async function arenaDesk(params){
  const {q:term='',level='0',offset='0'}=params;
  check(typeof term==='string'&&/^[\p{L}\p{N}_. -]{0,32}$/u.test(term)&&number(+level,levelCount)&&number(+offset,1000000)&&+offset%20===0);
  return readReport(async q=>{
    const [rules]=await q('SELECT prize,revision FROM arena_rules WHERE id=1');
    const live=await q(`SELECT m.room,m.level,m.starts,m.expires,m.a,m.b,${handle} AS firstName,COALESCE(t.username,v.name) AS secondName
      FROM arena_rooms m JOIN players p ON p.id=m.a ${aliases} JOIN players v ON v.id=m.b
      LEFT JOIN player_registration t ON t.player_id=v.id WHERE expires>? ORDER BY starts DESC,expires LIMIT 51`,[now()]);
    const args=[],where=['(m.player<m.rival OR m.rival IS NULL)'];
    if(+level){where.push('m.level=?');args.push(+level);}
    if(term.trim()){
      where.push(`(m.room=? OR m.player=? OR m.rival=? OR LOWER(${handle})=LOWER(?) OR LOWER(COALESCE(t.username,v.name))=LOWER(?))`);
      const value=term.trim();args.push(value.toUpperCase(),value.toUpperCase(),value.toUpperCase(),value,value);
    }
    const source=`FROM arena_matches m JOIN players p ON p.id=m.player ${aliases}
      LEFT JOIN players v ON v.id=m.rival LEFT JOIN player_registration t ON t.player_id=v.id
      WHERE ${where.join(' AND ')}`;
    const [stats]=await q(`SELECT COUNT(*) games,COUNT(IF(m.outcome='draw',1,NULL)) draws,
      COUNT(IF(m.reason='First escape',1,NULL)) escapes,ROUND(AVG(m.ms)) average ${source}`,args);
    const rows=await q(`SELECT ${columns},m.player,m.rival,${handle} AS firstName,COALESCE(t.username,v.name) AS secondName,
      (SELECT SUM(z.coins) FROM arena_matches z WHERE z.room=m.room) paid ${source}
      ORDER BY m.finished DESC,m.room DESC LIMIT 20 OFFSET ${+offset}`,args);
    const scores=await q(`SELECT m.player,${handle} name,${aggregate},SUM(m.coins) coins,MAX(m.points) best
      FROM arena_matches m JOIN players p ON p.id=m.player ${aliases} WHERE 1=1
      ${+level?'AND m.level=?':''} ${term.trim()?'AND (m.player=? OR LOWER('+handle+')=LOWER(?) OR m.room=?)':''}
      GROUP BY m.player,p.name,r.username ORDER BY wins DESC,losses,draws DESC,m.player LIMIT 20`,
      [...(+level?[+level]:[]),...(term.trim()?[term.trim().toUpperCase(),term.trim(),term.trim().toUpperCase()]:[])]);
    return {rules,live:live.slice(0,50),moreLive:live.length>50,stats,rows,scores,at:now()};
  });
}
export async function arenaPrize(body,actor){
  const {revision,prize,reason}=body||{};
  check(number(revision,10000000)&&number(prize,1000)&&typeof reason==='string'&&reason.trim().length>=5&&reason.length<=120&&!/[<>\p{Cc}]/u.test(reason),422);
  return transaction(async q=>{
    const result=await q('UPDATE arena_rules SET prize=?,revision=revision+1 WHERE id=1 AND revision=?',[prize,revision]);
    check(result.affectedRows===1,409);
    await q('INSERT INTO reward_audit(at_time,actor,subject,detail) VALUES(?,?,?,?)',
      [now(),actor,'Arena daily win',prize+' coins · '+reason.trim()]);
  });
}
