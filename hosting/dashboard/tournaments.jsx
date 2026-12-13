import {Replay} from './layout.jsx';
import React,{useState} from 'react';
const utc=t=>new Date(t*1000).toISOString().slice(0,16);
export default function Tournaments({data,selected,select,request,reload,expire,roles,vaults,Table}){
 const r=data.events.find(x=>x.id===selected),canPublish=roles.some(x=>['security','publisher'].includes(x)),canReview=roles.some(x=>['security','moderator'].includes(x));
 const [reason,note]=useState(''),[error,fail]=useState(''),[busy,wait]=useState(false);
 const [confirm,setConfirm]=useState('');
 async function write(action,fields={}){
   if(busy)return;wait(true);fail('');
   try{await request('tournaments',{id:selected,revision:r?.revision||0,reason,action,...fields});select(fields.id||selected);reload();note('')}
   catch(e){if(e.status===401)expire();else fail(e.status===409?'Check the event window, open appeals and latest revision. Overlapping events for this vault and difficulty cannot open together.':e.message)}finally{wait(false)}
 }
 const [evidence,display]=useState(null);
 async function replay(player){
   wait(true);fail('');try{display(await request('recording?'+new URLSearchParams({id:selected,player})))}
   catch(e){if(e.status===401)expire();else fail(e.message)}finally{wait(false)}
 }
 const blocked=busy||reason.trim().length<3;
 return <div className="content-desk studio"><section className="panel content-index"><div className="row"><h2>Event calendar</h2>{canPublish&&selected&&<button onClick={()=>select('')}>New event</button>}</div>
 {data.events.length?<div className="library-grid">{data.events.map(t=><button className="library-item" aria-pressed={selected===t.id} onClick={()=>select(t.id)} key={t.id}><b>{t.title}</b><small>{utc(t.starts).replace('T',' ')} UTC · {t.status}</small></button>)}</div>:<p>No tournaments scheduled.</p>}</section>
 {(r||canPublish)&&<section className="panel"><h2>{r?.title||'Schedule tournament'}</h2>
 {(canPublish||r?.status==='open')&&<label>Change or review reason<input value={reason} onChange={e=>note(e.target.value)} maxLength="140"/></label>}
 {canPublish&&(!r||r.status==='draft')?<form className="desk-form" onSubmit={e=>{e.preventDefault();const f=new FormData(e.currentTarget);
  write('draft',{id:f.get('id'),title:f.get('title'),starts:Date.parse(f.get('starts')+'Z')/1000,ends:Date.parse(f.get('ends')+'Z')/1000,level:+f.get('level'),mode:+f.get('mode'),coins:+f.get('coins'),variant:f.get('variant'),layoutRevision:data.layouts.find(l=>l.id===f.get('variant'))?.revision})}}>
 <label>Event ID<input name="id" readOnly={!!r} defaultValue={r?.id||''} required placeholder="neon-sprint"/></label><label>Title<input name="title" required minLength="2" maxLength="52" defaultValue={r?.title}/></label>
 {[['starts','Starts (UTC)',0],['ends','Ends (UTC)',86400]].map(([key,title,offset])=><label key={key}>{title}<input type="datetime-local" name={key} required defaultValue={utc(r?.[key]||Date.now()/1000+offset)}/></label>)}
 <label>Vault<select name="level" defaultValue={r?.level||1}>{vaults.map((v,i)=><option key={v} value={i+1}>{v}</option>)}</select></label>
 <label>Difficulty<select name="mode" defaultValue={r?.mode??1}>{['Relaxed','Normal','Expert'].map((v,i)=><option key={v} value={i}>{v}</option>)}</select></label>
 <label>Layout revision<select name="variant" defaultValue={r?.variant||''}><option value="">Campaign layout</option>{data.layouts.map(l=><option key={l.id} value={l.id}>{l.id} · v{l.revision}</option>)}</select></label>
 <label>Winner's event coins<input type="number" name="coins" min="0" max="10000" required defaultValue={r?.coins??100}/></label><button disabled={blocked}>Save tournament draft</button></form>:
 r&&<p>{vaults[r.level-1]} · {['Relaxed','Normal','Expert'][r.mode]} · Rules v{r.version} · {r.coins} coins for first place. Ends {utc(r.ends).replace('T',' ')} UTC.</p>}
 {canPublish&&r&&<div className="quick-actions">{r.status==='draft'&&<button disabled={blocked} onClick={()=>write('publish')}>Open tournament</button>}
 {r.status==='open'&&<button disabled={blocked||!!confirm||Date.now()/1000<r.ends+86400} onClick={()=>setConfirm('settle')}>Finalize and award coins</button>}
 {['open','draft'].includes(r.status)&&<button disabled={blocked||!!confirm} onClick={()=>setConfirm('cancel')}>Cancel tournament</button>}</div>}
 {confirm&&<div className="action-form" role="group" aria-label="Confirm tournament change"><p>{confirm==='cancel'?'Cancel “'+r.title+'”? Players will no longer be able to enter or earn its prize.':'Finalize “'+r.title+'” and credit its winner? The final standings will be locked.'}</p><div className="quick-actions"><button autoFocus disabled={busy} onClick={()=>setConfirm('')}>Go back</button><button disabled={blocked} onClick={()=>{const action=confirm;setConfirm('');write(action)}}>{confirm==='cancel'?'Confirm cancellation':'Confirm award'}</button></div></div>}
 {r?.status==='open'&&<p>Players may appeal for 24 hours after the end. Review open appeals before awarding the prize.</p>}{error&&<p role="alert">{error}</p>}</section>}
 {r&&<section className="panel wide"><h2>Entries and appeals</h2><Table titles={['Player','Score','Time','Appeal','Review']}>{data.entries.map(e=><tr key={e.player}><td>{e.name}</td><td>{e.points??'—'}</td><td>{e.ms?e.ms/1000+'s':'—'}</td><td>{e.appeal||'—'} {e.decision}</td><td>{e.excluded?'Excluded':'Eligible'}{canReview&&e.points!=null&&<button disabled={busy} onClick={()=>replay(e.player)}>Review replay</button>}{canReview&&r.status==='open'&&<div className="quick-actions"><button disabled={blocked} onClick={()=>write('review',{player:e.player,exclude:false})}>Allow result</button><button disabled={blocked} onClick={()=>write('review',{player:e.player,exclude:true})}>Exclude result</button></div>}</td></tr>)}</Table></section>}
 {evidence&&<section className="panel wide"><div className="row"><h2>Verified replay</h2><button onClick={()=>display(null)}>Close replay</button></div><Replay evidence={evidence}/></section>}
 <section className="panel wide"><h2>Event history</h2>{data.history.length?data.history.map((h,i)=><div className="kv" key={i}>{h.event_id} · {h.action}<span>{h.reason} · {h.actor}</span></div>):<p>No tournament changes recorded.</p>}</section></div>;
}
