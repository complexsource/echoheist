// Run on a trusted backup worker outside the game server. Node 24 and MariaDB CLI.
import {readFileSync,statSync,openSync,fsyncSync,closeSync,writeSync,linkSync,unlinkSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {randomBytes,createCipheriv,createDecipheriv,createHash} from 'node:crypto';
import {gzipSync,gunzipSync} from 'node:zlib';

const cap=256*1024*1024, magic=Buffer.from('EHDB01');
const [action,path,database]=process.argv.slice(2);
const need=ok=>{if(!ok)throw Error('Guard failed')};
const keyPath=()=>resolve(process.env.ECHO_BACKUP_KEY_FILE);
function checkFile(file){
  const s=statSync(file);
  need(s.isFile() && (process.platform==='win32' || (s.mode&0o077)===0));
}
function db(client,args,input){
  const fixture=process.env.ECHO_FIXTURE_CONTAINER;
  let cmd=client;
  if(fixture){
    need(/^echo-db-[a-f0-9]{8}$/.test(fixture));
    // Isolated test service only. Neither arguments nor logs contain passwords.
    cmd='docker';
    args=['exec','-i',fixture,'sh','-ec','export MYSQL_PWD="$MARIADB_ROOT_PASSWORD"; exec "$@"','fixture',client,'-uroot',...args];
  }else{
    const config=resolve(process.env.ECHO_DB_OPTIONS);
    checkFile(config);
    args=['--defaults-file='+config,...args];
  }
  const result=spawnSync(cmd,args,{input,windowsHide:true,maxBuffer:cap,timeout:240000});
  need(result.status===0 && !result.error);
  return result.stdout;
}
function save(file,payload){
  const tmp=file+'.'+randomBytes(12).toString('hex')+'.pending';
  const fd=openSync(tmp,'wx',0o600);
  try{
    try{
      let pos=0;
      while(pos<payload.length){const n=writeSync(fd,payload,pos,payload.length-pos);need(n>0);pos+=n;}
      fsyncSync(fd);
    }finally{closeSync(fd)}
    linkSync(tmp,file); // atomic, no replacement
  }finally{unlinkSync(tmp)}
}
function run(){
  need(['backup','verify','restore'].includes(action) && path);
  checkFile(keyPath());
  const key=readFileSync(keyPath());need(key.length===32);
  if(action==='backup'){
    need(/^[a-zA-Z0-9_]{1,64}$/.test(database||'') && statSync(path).isDirectory());
    const contents=db('mariadb-dump',['--single-transaction','--quick','--skip-lock-tables',
        '--skip-add-drop-table','--skip-triggers','--hex-blob','--default-character-set=utf8mb4',database]);
    need(contents.includes('CREATE TABLE `players`') && contents.includes('CREATE TABLE `scores`'));
    const iv=randomBytes(12),ts=Buffer.alloc(8);ts.writeBigUInt64BE(BigInt(Date.now()));
    const head=Buffer.concat([magic,ts,iv]);
    const cipher=createCipheriv('aes-256-gcm',key,iv);
    cipher.setAAD(head);
    const data=Buffer.concat([head,cipher.update(gzipSync(contents)),cipher.final(),cipher.getAuthTag()]);
    const name='echo-'+ts.readBigUInt64BE()+'-'+iv.toString('hex')+'.ehdb';
    save(join(path,name),data);
    console.log(name,createHash('sha256').update(data).digest('hex'));return;
  }
  need(statSync(path).size<=cap+1048576);
  const data=readFileSync(path);
  need(data.length>42 && data.subarray(0,6).equals(magic));
  const decipher=createDecipheriv('aes-256-gcm',key,data.subarray(14,26),{authTagLength:16});
  decipher.setAAD(data.subarray(0,26));
  decipher.setAuthTag(data.subarray(-16));
  // Authenticate the entire archive before starting any SQL process.
  const sql=gunzipSync(Buffer.concat([decipher.update(data.subarray(26,-16)),decipher.final()]),{maxOutputLength:cap});
  need(sql.includes('CREATE TABLE `players`') && sql.includes('CREATE TABLE `scores`'));
  if(action==='restore'){
    need(/^rehearsal_[a-z0-9]{8,32}$/.test(database||''));
    // CREATE without IF NOT EXISTS refuses to touch an existing database.
    db('mariadb',['-e','CREATE DATABASE `'+database+'` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci']);
    db('mariadb',['--binary-mode','--default-character-set=utf8mb4',database],sql);
  }
  console.log(action,'OK',new Date(Number(data.readBigUInt64BE(6))).toISOString(),sql.length);
}
try{run()}catch{console.error('Backup operation failed. Check key, archive, client access, size limit and fresh restore name.');process.exitCode=1;}
