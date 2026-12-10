// Run only from an operator machine, never through an HTTP route.
import { DatabaseSync } from 'node:sqlite';
import { init,pool,transaction } from './db.mjs';
const [source,flag]=process.argv.slice(2);
if(!source||!['--check','--apply'].includes(flag))throw Error('Use import.mjs path/to/echo.db --check or --apply');
const db=new DatabaseSync(source,{readOnly:true});
const tables={
 players:'id,name,avatar,save,rev,login,streak,loginTotal,recovery,recoveryUntil,invite,inviteUntil',
 sessions:'hash,id,expires',providers:'provider,sub,id',friends:'a,b,confirmed',
 scores:'id,level,mode,kind,period,points,ms,tape,fast,version',
 challenges:'sender,recipient,level,mode,points,ms,tape,expires,version',
 wins:'id,day,level,kind,clean,echo'
};
const rollback=new Error('dry run');
try {
  db.exec('BEGIN');
  if(db.prepare('PRAGMA integrity_check').get().integrity_check!=='ok'||db.prepare('PRAGMA foreign_key_check').get())
    throw Error('SQLite integrity check failed');
  await init();
  await transaction(async q=>{
    if((await q('SELECT id FROM players LIMIT 1 FOR UPDATE')).length)throw Error('Import requires an empty destination. No data was replaced.');
    for(const [table,columns] of Object.entries(tables)){
      const names=columns.split(','),slots=names.map(()=>'?').join(',');
      const insert='INSERT INTO '+table+' ('+columns+') VALUES('+slots+')';
      let n=0;
      for(const row of db.prepare('SELECT '+columns+' FROM '+table).iterate()){
        await q(insert,names.map(k=>row[k]));
        n++;
      }
      const [r]=await q('SELECT COUNT(*) n FROM '+table);
      if(r.n!==n)throw Error('Count mismatch on '+table);
      console.log(table,n);
    }
    if(flag==='--check')throw rollback;
  });
  console.log('Imported and committed.');
} catch(e) {
  if(e===rollback)console.log('Validation passed. All imported rows rolled back.');
  else {console.error(e.code||'Import failed',e.code?'No player details logged.':e.message);process.exitCode=1;}
} finally {db.close();await pool.end();}
