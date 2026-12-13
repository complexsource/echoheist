import {check,now,query,transaction} from './db.mjs';
import {renameProfile,staffProfile} from './registration.mjs';
import {notice} from './sharing.mjs';

const validId=id=>typeof id==='string' && /^[A-F0-9]{16}$/.test(id);
const accountType="COALESCE((SELECT provider FROM providers WHERE id=p.id ORDER BY FIELD(provider,'Google','Apple','Email') LIMIT 1),'Guest')";
const joinProfile=' FROM players p LEFT JOIN player_registration r ON r.player_id=p.id LEFT JOIN player_control c ON c.player=p.id ';
const reasons=['Player request','Profile correction','Policy violation','Review completed','Test account cleanup'];

export async function directory(params,version){
  const {q='',type='',status=''}=params,offset=Number(params.offset||0);
  check(typeof q==='string'&&q.length<=64&&['','Guest','Google','Apple','Email'].includes(type)&&['','active','suspended'].includes(status));
  check(Number.isSafeInteger(offset)&&offset>=0&&offset<=1000000);
  const terms=[],args=[];
  if(q.trim()){terms.push('(LOCATE(UPPER(?),UPPER(COALESCE(r.username,p.name)))>0 OR LOCATE(UPPER(?),p.id)>0)');args.push(q.trim(),q.trim());}
  if(type){terms.push(accountType+'=?');args.push(type);}
  if(status){terms.push('COALESCE(c.suspended,0)=?');args.push(Number(status==='suspended'));}
  const rows=await query(`SELECT p.id,COALESCE(r.username,p.name) name,p.avatar,p.rev,p.lastSeen,p.streak,p.hidden,
    ${accountType} accountType,COALESCE(c.suspended,0) suspended,
    (SELECT COUNT(*) FROM scores s WHERE s.id=p.id AND fast=0 AND version=?) records
    ${joinProfile}${terms.length?'WHERE '+terms.join(' AND '):''} ORDER BY p.lastSeen DESC,p.id LIMIT 21 OFFSET ${offset}`,[version,...args]);
  return {rows:rows.slice(0,20),more:rows.length>20};
}

export async function accountActivity(id,version){
  check(validId(id));
  const [row]=await query(`SELECT p.save,p.loginTotal,p.streak,${accountType} accountType,
    c.authenticated,COALESCE(c.suspended,0) suspended,COALESCE(c.revision,0) revision ${joinProfile} WHERE p.id=?`,[id]);
  check(row,404);
  const {save,...account}=row;
  const profile=save?JSON.parse(save):null;
  const progress=profile?{unlocked:profile.Unlocked,clears:profile.Clears,clean:profile.Clean,
    medals:profile.Medals,stars:profile.Stars||[],wins:profile.LocalWins||0}:null;
  // Match the operations campaign board's sharing rules and stable tie break.
  const records=await query(`WITH categories AS (
      SELECT level,mode FROM scores WHERE id=? AND version=? AND kind='campaign' AND period=0 AND fast=0
    ), ranked AS (
      SELECT s.id,s.level,s.mode,ROW_NUMBER() OVER(PARTITION BY s.level,s.mode ORDER BY s.points DESC,s.ms,s.id) position
      FROM categories k JOIN scores s ON s.level=k.level AND s.mode=k.mode JOIN players p ON p.id=s.id
      JOIN player_sharing sh ON sh.id=s.id LEFT JOIN player_control c ON c.player=s.id
      WHERE s.version=? AND s.kind='campaign' AND s.period=0 AND s.fast=0 AND p.hidden=0 AND COALESCE(c.suspended,0)=0
      AND sh.notice=? AND sh.rankings=1
    ) SELECT s.level,s.mode,s.points,s.ms,r.position FROM scores s LEFT JOIN ranked r ON r.id=s.id AND r.level=s.level AND r.mode=s.mode
      WHERE s.id=? AND s.version=? AND s.kind='campaign' AND s.period=0 AND s.fast=0 ORDER BY s.level,s.mode`,
    [id,version,version,notice,id,version]);
  const events=await query(`SELECT t.id,t.title,t.status,e.joined,e.points,e.place,e.excluded FROM tournament_entries e
    JOIN tournaments t ON t.id=e.event_id WHERE e.player=? ORDER BY e.joined DESC,t.id LIMIT 100`,[id]);
  return {account,progress,records,events};
}

async function audit(q,id,actor,action,reason){
  await q('INSERT INTO player_account_audit(player,actor,action,reason,occurred) VALUES(?,?,?,?,?)',[id,actor,action,reason,now()]);
}
export async function privateIdentity(id,actor){
  check(validId(id));
  return transaction(async q=>{
    const [r]=await q(`SELECT p.id,r.details,g.details defaults FROM players p LEFT JOIN player_registration r ON r.player_id=p.id
      LEFT JOIN google_profile_defaults g ON g.player_id=p.id WHERE p.id=? FOR UPDATE`,[id]);
    check(r,404);
    const result=(r.details||r.defaults)?staffProfile(r.details,r.defaults):{age:null,email:null,fullName:null};
    await audit(q,id,actor,'View identity','Support review');
    return result;
  });
}

async function erase(q,id){
  // Prevent delayed analytics batches and outstanding provider returns from restoring removed data.
  await q(`INSERT INTO erased_measurements(digest,expires) SELECT digest,? FROM measurement_streams WHERE player=?
    ON DUPLICATE KEY UPDATE expires=GREATEST(expires,VALUES(expires))`,[now()+31*86400,id]);
  await q('DELETE FROM measurement_streams WHERE player=?',[id]);
  const providers=await q('SELECT provider,sub FROM providers WHERE id=?',[id]);
  for(const {provider,sub} of providers){
    await q('DELETE FROM login_codes WHERE provider=? AND sub=?',[provider,sub]);
    await q('DELETE FROM sign_in_codes WHERE provider=? AND subject=?',[provider,sub]);
    if(provider==='Email')await q('DELETE FROM mail_cooldowns WHERE recipient=?',[sub]);
    if(provider==='Google'){
      await q('DELETE d FROM google_pending_defaults d JOIN google_signin_attempts a ON a.digest=d.digest WHERE a.subject=?',[sub]);
      await q('DELETE f FROM google_return_flow f JOIN google_signin_attempts a ON a.device=f.device WHERE a.subject=?',[sub]);
      await q('DELETE FROM google_signin_attempts WHERE subject=?',[sub]);
    }
  }
  await q("UPDATE moderation SET reason='Account erased' WHERE player=?",[id]);
  await q("UPDATE support_actions SET reason='Account erased' WHERE player=?",[id]);
  await q("UPDATE player_reports SET decision=IF(decision IS NULL,NULL,'Account erased') WHERE reporter=? OR subject=?",[id,id]);
  await q('DELETE FROM players WHERE id=?',[id]);
}

export async function changePlayer(body,actor){
  const {id,action,revision,reason}=body||{};
  check(validId(id)&&['edit','suspend','reactivate','delete'].includes(action)&&reasons.includes(reason),422);
  check(Number.isSafeInteger(revision)&&revision>=0,422);
  return transaction(async q=>{
    const [p]=await q('SELECT id FROM players WHERE id=? FOR UPDATE',[id]);check(p,404);
    const [state]=await q('SELECT suspended,revision FROM player_control WHERE player=? FOR UPDATE',[id]);
    check(revision===(state?.revision||0),409);
    if(action==='delete'){
      check(body.confirmId===id,422);
      await audit(q,id,actor,'Delete account',reason);
      await erase(q,id);
      return;
    }
    let suspended=!!state?.suspended;
    if(action==='edit'){
      const username=body.username;
      const [record]=await q('SELECT details FROM player_registration WHERE player_id=? FOR UPDATE',[id]);
      if(record){
        check(typeof username==='string'&&/^[A-Za-z][A-Za-z0-9_]{2,19}$/.test(username),422);
        check(body.fullName===undefined||typeof body.fullName==='string',422);
        const details=body.fullName===undefined?record.details:renameProfile(record.details,body.fullName.normalize('NFC').trim());
        try{await q('UPDATE player_registration SET username=?,details=? WHERE player_id=?',[username,details,id]);}
        catch(e){if(e.code==='ER_DUP_ENTRY')throw Object.assign(Error('Username already taken'),{status:409});throw e;}
      }else check(typeof username==='string'&&/^[A-Za-z0-9 _-]{3,16}$/.test(username)&&body.fullName===undefined,422);
      await q('UPDATE players SET name=? WHERE id=?',[username.slice(0,16),id]);
    }else{
      check(suspended!==(action==='suspend'),409);suspended=action==='suspend';
      if(suspended){
        await q('DELETE FROM sessions WHERE id=?',[id]);
        await q('UPDATE players SET invite=NULL,inviteUntil=0 WHERE id=?',[id]);
      }
    }
    await q(`INSERT INTO player_control(player,suspended,revision) VALUES(?,?,1)
      ON DUPLICATE KEY UPDATE suspended=VALUES(suspended),revision=revision+1`,[id,Number(suspended)]);
    await audit(q,id,actor,{edit:'Edit profile',suspend:'Suspend',reactivate:'Reactivate'}[action],reason);
  });
}
