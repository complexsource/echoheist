import React,{useState} from 'react';

function Award({rules,request,reload,expire}){
 const [busy,setBusy]=useState(false),[error,fail]=useState('');
 async function save(e){
   e.preventDefault();
   const form=e.currentTarget,values=new FormData(form);
   setBusy(true);fail('');
   try{
     await request('arena-prize',{revision:rules.revision,prize:Number(values.get('coins')),reason:values.get('reason')});
     form.reset();reload();
   }catch(err){if(err.status===401)expire();else fail(err.message)}
   finally{setBusy(false)}
 }
 return <section className="panel"><h2>Daily escape reward</h2>
  <p>The first escape win against an active rival each UTC day earns event coins. Set zero to disable future awards. Forfeits, disconnects and timeouts never pay.</p>
  <form className="arena-tools" onSubmit={save}>
   <label>Event coins<input name="coins" defaultValue={rules.prize} type="number" min="0" max="1000" required/></label>
   <label>Change reason<input name="reason" minLength="5" maxLength="120" required/></label>
   <button className="primary" disabled={busy}>{busy?'Saving…':'Save arena reward'}</button>
  </form>{error&&<p role="alert">{error}</p>}
 </section>
}

export default function Arena({data,filters,change,request,reload,expire,roles,vaults,Table,stamp}){
 const {stats,live,rows,scores,rules}=data;
 const apply=(q,level=filters.level)=>change({q,level,offset:0});
 function find(e){
   e.preventDefault();
   const f=new FormData(e.currentTarget);
   apply(f.get('q').trim(),Number(f.get('level')));
 }
 const runner=(id,name)=>id?<button className="arena-link" onClick={()=>apply(id)} title={name+' · '+id}>{name}</button>:<span>Deleted player</span>;
 return <div className="arena-desk">
  <div className="arena-summary">{[['Matches',stats.games],['First escapes',stats.escapes],['Draws',stats.draws],['Mean duration',stats.average!=null?(stats.average/1000).toFixed(1)+' s':'—']].map(([label,value])=>
   <section className="panel" key={label}><small>{label}</small><strong>{value}</strong></section>)}</div>
  <section className="panel arena-history"><h2>Match history</h2>
   <form className="arena-tools" onSubmit={find} key={filters.q+':'+filters.level}>
    <label>Username, player ID or match ID<input name="q" type="search" defaultValue={filters.q} maxLength="32" pattern="[\p{L}\p{N}_. \-]*"/></label>
    <label>Vault<select aria-label="Vault" defaultValue={filters.level} name="level"><option value="0">All vaults</option>{vaults.map((v,i)=><option key={v} value={i+1}>{v}</option>)}</select></label>
    <button className="primary">Find matches</button><button type="reset" onClick={()=>apply('',0)}>Clear filters</button>
   </form>
   <p>Both scores freeze at the result. An escape wins immediately, even with fewer points. Points decide a timeout.</p>
   <Table titles={['Finished · local time','Vault','Runners','Points','Crystals','Winner','Decision','Duration','Coins']}>{rows.map(r=>
    <tr key={r.room}><td><div className="name">{stamp(r.at)}<code>{r.room}</code></div></td><td>{vaults[r.level-1]}</td>
     <td><div className="arena-pair">{runner(r.player,r.firstName)}{runner(r.rival,r.secondName)}</div></td>
     <td><div className="arena-pair"><span>{r.points}</span><span>{r.other}</span></div></td>
     <td><div className="arena-pair"><span>{r.crystals}</span><span>{r.oppCrystals}</span></div></td>
     <td className="arena-winner">{r.outcome==='draw'?'Draw':r.outcome==='win'?r.firstName:r.secondName||'Deleted player'}</td>
     <td>{r.reason}</td><td>{(r.ms/1000).toFixed(2)} s</td><td>{r.paid}</td></tr>)}</Table>
   <div className="row pager"><button disabled={!filters.offset} onClick={()=>change({...filters,offset:filters.offset-20})}>Previous</button>
    <span>{stats.games?filters.offset+1:0}–{filters.offset+rows.length} of {stats.games}</span>
    <button disabled={filters.offset+20>=stats.games} onClick={()=>change({...filters,offset:filters.offset+20})}>Next</button></div>
  </section>
  <section className="panel"><h2>Player performance</h2><p>Top 20 by wins for this selection. Win rate includes draws in the total.</p>
   <Table titles={['Player','Matches','Wins','Losses','Draws','Win rate','Best score','Coins']}>{scores.map(s=>
    <tr key={s.player}><td><div className="name">{runner(s.player,s.name)}<code>{s.player}</code></div></td><td>{s.games}</td><td>{s.wins}</td><td>{s.losses}</td><td>{s.draws}</td>
    <td>{(100*s.wins/s.games).toFixed(1)}%</td><td>{s.best}</td><td>{s.coins}</td></tr>)}</Table>
  </section>
  <section className="panel"><h2>Live rooms · {live.length}{data.moreLive?'+' : ''}</h2>
   <p>All vaults as of {stamp(data.at)}. Refresh for the latest activity.</p>
   <Table titles={['Room','Vault','Runners','State']}>{live.map(m=>
    <tr key={m.room}><td><code>{m.room}</code></td><td>{vaults[m.level-1]}</td><td>{m.firstName} / {m.secondName}</td>
    <td>{!m.starts?'Waiting':m.starts>data.at*1000?'Countdown':data.at*1000-m.starts>=240000?'Expiring':'Racing'}</td></tr>)}</Table>
  </section>
  {roles.some(r=>r==='publisher'||r==='security')&&<Award key={rules.revision} {...{rules,request,reload,expire}}/>}
 </div>
}
