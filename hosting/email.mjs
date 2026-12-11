import {createHmac} from 'node:crypto';
import nodemailer from 'nodemailer';
import {key,hash,now,transaction,query,check} from './db.mjs';

export function mailSettings(){
  const {ECHO_SMTP_USER:user,ECHO_SMTP_PASSWORD:pass,ECHO_EMAIL_SECRET:secret}=process.env;
  if(!user||!pass||!secret||!/^[A-Fa-f0-9]{64}$/.test(secret)||user!=='echoheist@cxsource.tech')return null;
  const mail=nodemailer.createTransport({host:'smtp.hostinger.com',port:465,secure:true,
    tls:{minVersion:'TLSv1.2',rejectUnauthorized:true},auth:{user,pass},
    connectionTimeout:5000,greetingTimeout:5000,socketTimeout:8000,disableFileAccess:true,disableUrlAccess:true});
  return {secret,send:msg=>mail.sendMail({from:{name:'Echo Heist · CXSOURCE',address:user},...msg})};
}

export async function sendCode(req,config){
  const email=req.body?.email;
  check(typeof email==='string' && email.length<=254 &&
    /^[A-Z0-9_%+.-]{1,64}@[A-Z0-9-]+(?:\.[A-Z0-9-]+)+$/i.test(email)&&!email.includes('..'));
  const address=email.toLowerCase();
  const sub=createHmac('sha256',Buffer.from(config.secret,'hex')).update(address).digest('hex').toUpperCase();
  const code=key(8),digest=hash(code);
  await transaction(async q=>{
    await q('INSERT IGNORE INTO mail_cooldowns(recipient,available) VALUES(?,0)',[sub]);
    const sent=await q('UPDATE mail_cooldowns SET available=? WHERE recipient=? AND available<=?',[now()+90,sub,now()]);
    check(sent.affectedRows===1,429);
    await q("DELETE FROM sign_in_codes WHERE session_hash=? AND provider='Email'",[req.sessionHash]);
    await q("INSERT INTO sign_in_codes(digest,provider,subject,session_hash,expires) VALUES(?,'Email',?,?,?)",
      [digest,sub,req.sessionHash,now()+600]);
  });
  try{
    await config.send({to:address,subject:'Your Echo Heist sign-in code',
      text:'Your code is '+code+'. Enter it only in the Echo Heist game where you requested it. It expires in 10 minutes. Never share it. If you did not request it, you can ignore this message.\n\nCXSOURCE · echoheist@cxsource.tech'});
  }catch{
    await query('DELETE FROM sign_in_codes WHERE digest=?',[digest]);check(false,503);
  }
}
