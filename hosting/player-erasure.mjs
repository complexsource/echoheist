import {now} from './db.mjs';

export async function erasePlayer(q,id){
  await q('SELECT id FROM players WHERE id=? FOR UPDATE',[id]);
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
