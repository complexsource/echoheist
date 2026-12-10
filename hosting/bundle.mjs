import { build } from 'esbuild-wasm';
import { copyFile,mkdir } from 'node:fs/promises';

process.chdir(import.meta.dirname);
await mkdir('dist',{recursive:true});
await build({absWorkingDir:import.meta.dirname,entryPoints:['dashboard/admin.jsx'],bundle:true,format:'esm',target:'es2020',
  outfile:'dist/admin.js',minify:true,legalComments:'eof',define:{'process.env.NODE_ENV':'"production"'}});
for(const file of ['index.html','admin.css'])await copyFile('dashboard/'+file,'dist/'+file);
