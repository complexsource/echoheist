import { unzipSync } from 'fflate';
import { readFile, writeFile, mkdir, copyFile } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { dirname } from 'node:path';
import { createHash } from 'node:crypto';
import './bundle.mjs';

process.chdir(import.meta.dirname);
const sha=b=>createHash('sha256').update(b).digest('hex');
const manifest=JSON.parse(await readFile('release/manifest.json','utf8'));
for (const [source,digest] of Object.entries(manifest.rulesSource)) {
  const path='../game/Assets/Runner/'+source;
  if (existsSync(path) && sha((await readFile(path,'utf8')).replaceAll('\r\n','\n'))!==digest)
    throw Error('The Unity rules changed. Export the player and run hosting/package.py --sync before deployment.');
}
for (const [pack,folder] of [['player','web'],['rules','runtime']]) {
  const bytes=await readFile('release/'+pack+'.zip');
  if(sha(bytes)!==manifest[pack])throw Error('Damaged release pack: '+pack);
  for (const [path,data] of Object.entries(unzipSync(bytes))) {
    if(!path.startsWith(folder+'/') || path.includes('..') || path.includes('\\') || path.includes(':'))
      throw Error('Unexpected archive entry');
    await mkdir(dirname(path),{recursive:true});
    await writeFile(path,data);
  }
}
// When the entire repo is available, shell-only changes can ship immediately.
for (const file of ['offline.js','game.webmanifest','runner.css','runner.js']) {
  const src='../web/runner/'+file;
  if(existsSync(src))await copyFile(src,'web/'+file);
}
console.log('Echo Heist player, replay verifier and operations dashboard ready.');
