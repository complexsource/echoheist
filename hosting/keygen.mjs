// Create credentials on the operator's PC only. Never copy a raw dashboard key to the host.
import { randomBytes,createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';

const [envFile,scope]=process.argv.slice(2);
if(!['local','production'].includes(scope)||!envFile)throw Error('Specify a private env file and local or production');
const dir=resolve(process.env.LOCALAPPDATA||process.env.HOME,'EchoHeist');
await mkdir(dir,{recursive:true,mode:0o700});
const file=resolve(dir,scope+'-dashboard-key.txt');
const env=await readFile(envFile,'utf8');
if(/^ADMIN_KEY_HASH=/m.test(env))throw Error('An admin key is already configured.');
const token=randomBytes(32).toString('base64url');
await writeFile(file,token+'\n',{flag:'wx',mode:0o600});
const digest=createHash('sha256').update(token).digest('hex').toUpperCase();
await writeFile(envFile,env.trimEnd()+'\nADMIN_KEY_HASH='+digest+'\n',{mode:0o600});
console.log('Dashboard key saved privately at',file);
