import {createHmac,timingSafeEqual} from 'node:crypto';
import {hash,check,transaction} from './db.mjs';

const roleNames=['support','moderator','publisher','analyst','security'];
export function staff(origin){
  const raw=process.env.ECHO_OPERATORS;
  if(!raw){
    const fingerprint=process.env.ADMIN_KEY_HASH||'';
    if(!/^[A-F0-9]{64}$/.test(fingerprint))return [];
    const isolated=['127.0.0.1','localhost'].includes(origin.hostname) ||
      origin.origin==='https://staging.echo.invalid' && process.env.ECHO_ISOLATED_TEST==='1';
    // A missing or cleared live configuration must not silently downgrade MFA.
    return isolated?[{id:'bootstrap',digest:fingerprint,roles:roleNames,fingerprint}]:[];
  }
  const users=JSON.parse(raw);
  if(!Array.isArray(users)||!users.length||users.length>40)throw Error('Invalid operator list');
  const ids=new Set(),digests=new Set(),seeds=new Set();
  return users.map(u=>{
    if(!u || typeof u.id!=='string' || typeof u.digest!=='string' || typeof u.totpHex!=='string' ||
      !/^[a-z0-9_-]{3,32}$/.test(u.id)||!/^[A-F0-9]{64}$/.test(u.digest)||
      !/^[0-9a-fA-F]{40}$/.test(u.totpHex)||!Array.isArray(u.roles)||!u.roles.length||
      !u.roles.every(r=>roleNames.includes(r))||ids.has(u.id)||digests.has(u.digest)||seeds.has(u.totpHex.toLowerCase()))
      throw Error('Invalid or duplicate staff credential');
    if(u.recovery!==undefined && (!Array.isArray(u.recovery)||u.recovery.length>12||
        new Set(u.recovery).size!==u.recovery.length||
        !u.recovery.every(s=>typeof s==='string'&&/^[A-F0-9]{64}$/.test(s))))
      throw Error('Invalid operator recovery configuration');
    ids.add(u.id);digests.add(u.digest);seeds.add(u.totpHex.toLowerCase());
    return {...u,fingerprint:hash(JSON.stringify([u.id,u.roles,u.digest,u.totpHex,u.recovery||[]]))};
  });
}
export function totp(hex,step){
  const data=Buffer.alloc(8);
  data.writeBigUInt64BE(BigInt(step));
  const mac=createHmac('sha1',Buffer.from(hex,'hex')).update(data).digest();
  const n=mac.readUInt32BE(mac[19]&15)&0x7fffffff;
  return String(n%1000000).padStart(6,'0');
}
export async function verifyOperator(operators,secret,code,seconds){
  check(typeof secret==='string' && secret.length>=32 && secret.length<=512,401);
  const digest=Buffer.from(hash(secret));
  const user=operators.find(u=>timingSafeEqual(digest,Buffer.from(u.digest)));
  check(user,401);
  if(!user.totpHex)return user;
  check(typeof code==='string',401);
  if(/^[A-Fa-f0-9]{20}$/.test(code)){
    const recovery=hash(code.toUpperCase());
    check(user.recovery?.some(v=>timingSafeEqual(Buffer.from(v),Buffer.from(recovery))),401);
    await transaction(async q=>{
      const used=await q('INSERT IGNORE INTO admin_recovery_used(digest,used_at) VALUES(?,?)',[recovery,seconds]);
      check(used.affectedRows===1,401);
      await q('DELETE FROM admin_sessions WHERE fingerprint=?',[user.fingerprint]);
    });
    return user;
  }
  check(/^[0-9]{6}$/.test(code),401);
  const time=Math.floor(seconds/30);
  const step=[time,time-1,time+1].find(t=>timingSafeEqual(Buffer.from(totp(user.totpHex,t)),Buffer.from(code)));
  check(step!==undefined,401);
  await transaction(async q=>{
    await q('INSERT IGNORE INTO admin_mfa(operator_id,last_step) VALUES(?,-1)',[user.id]);
    const changed=await q('UPDATE admin_mfa SET last_step=? WHERE operator_id=? AND last_step<?',[step,user.id,step]);
    check(changed.affectedRows===1,401);
  });
  return user;
}
