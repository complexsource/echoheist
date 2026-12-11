import {createHmac} from 'node:crypto';
import nodemailer from 'nodemailer';
import {key,hash,now,transaction,query,check} from './db.mjs';

const from={name:'Echo Heist · CXSOURCE',address:'echoheist@cxsource.tech'};
const gmailScope='https://www.googleapis.com/auth/gmail.send';

// A dedicated Workspace grant sends mail. Player sign-in never requests Gmail access.
function gmailSender(env){
  const {ECHO_GMAIL_CLIENT_ID:client_id,ECHO_GMAIL_CLIENT_SECRET:client_secret,
    ECHO_GMAIL_REFRESH_TOKEN:refresh_token}=env;
  if(![client_id,client_secret,refresh_token].every(v=>v&&/^\S+$/.test(v)) ||
    client_id===env.GOOGLE_CLIENT_ID)return null;
  const mime=nodemailer.createTransport({streamTransport:true,buffer:true,newline:'windows',
    disableFileAccess:true,disableUrlAccess:true});
  let token,expires=0,pending;
  async function refresh(){
    const response=await fetch('https://oauth2.googleapis.com/token',{
      method:'POST',body:new URLSearchParams({grant_type:'refresh_token',client_id,client_secret,refresh_token}),
      redirect:'error',signal:AbortSignal.timeout(5000)});
    check(response.ok,503);
    const data=await response.json();
    check(data.token_type==='Bearer' && data.scope===gmailScope &&
      typeof data.access_token==='string' && /^\S+$/.test(data.access_token) &&
      Number.isInteger(data.expires_in) && data.expires_in>60,503);
    expires=now()+data.expires_in-60;
    token=data.access_token;
    return token;
  }
  return async ({to,subject,text})=>{
    const {message}=await mime.sendMail({from,to,subject,text});
    const access=expires>now()?token:await (pending??=refresh().finally(()=>{pending=null;}));
    const response=await fetch('https://gmail.googleapis.com/gmail/v1/users/me/messages/send',{
      method:'POST',headers:{Authorization:'Bearer '+access,'Content-Type':'application/json'},
      body:JSON.stringify({raw:message.toString('base64url')}),redirect:'error',signal:AbortSignal.timeout(8000)});
    // No retry after a send. The previous request may already have delivered the code.
    if(response.status===401 && token===access){token=null;expires=0;}
    check(response.ok && (await response.json()).id,503);
  };
}

export function mailSettings(env=process.env){
  const {ECHO_SMTP_USER:user,ECHO_SMTP_PASSWORD:pass,ECHO_EMAIL_SECRET:secret,
    ECHO_EMAIL_PROVIDER:provider='hostinger'}=env;
  if(!secret||!/^[A-Fa-f0-9]{64}$/.test(secret))return null;
  if(provider==='gmail'){
    const send=gmailSender(env);
    return send?{secret,send}:null;
  }
  if(provider!=='hostinger'||!pass||user!==from.address)return null;
  const mail=nodemailer.createTransport({host:'smtp.hostinger.com',port:465,secure:true,
    tls:{minVersion:'TLSv1.2',rejectUnauthorized:true},auth:{user,pass},
    connectionTimeout:5000,greetingTimeout:5000,socketTimeout:8000,disableFileAccess:true,disableUrlAccess:true});
  return {secret,send:msg=>mail.sendMail({from,...msg})};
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
