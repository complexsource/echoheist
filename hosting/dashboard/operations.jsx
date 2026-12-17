import {chapters} from '../catalogue.mjs';
import {SupportAccess} from './health.jsx';
import {AccountControls,PlayerProgress} from './player-account.jsx';
import {SupportCoins} from './economy.jsx';
import {VaultDiagram} from './layout.jsx';
import React,{useEffect,useRef,useState} from 'react';

export const emptyFilters={from:'',to:'',platform:'',level:'',mode:'',build:''};
const dateLabel=n=>new Date(n*86400000).toISOString().slice(0,10);
const names={room_enter:'Passage entered',room_exit:'Passage cleared',relic:'Relic found',balcony:'High route taken',first_power:'New power used in run',welcome:'Welcome viewed',choose_guest:'Guest selected',choose_google:'Google selected',registered:'Profile completed',performance:'Frame timing',run_start:'Run started',checkpoint:'Checkpoint reached',hit:'Player hit',echo_link:'Echo linked',clear:'Vault cleared',fail:'Run failed',leave:'Run left'};
const services={guest:'Guest registration',google:'Google sign-in',saves:'Profile saves',rankings:'Public rankings',events:'Online events',purchases:'Purchases',advertising:'Advertising'};
export function Services({states}){
 return <section className="panel"><h2>Game availability</h2>{Object.entries(services).map(([key,title])=><div className="kv" key={key}>{title}<b className={states[key]?'enabled':''}>{states[key]?'Enabled':'Paused'}</b></div>)}</section>;
}
function csv(report,days){
 const rows=[['Date (UTC)','Active players or devices','Starts','Clears'],...days.map(x=>[dateLabel(x.day),x.people,x.starts,x.clears])];
 const file=new Blob([rows.map(r=>r.join(',')).join('\r\n')],{type:'text/csv;charset=utf-8'});
 const url=URL.createObjectURL(file),a=document.createElement('a');a.href=url;a.download='echo-heist-gameplay-'+report.from+'_'+report.to+'.csv';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
}
export function AnalyticsFilters({filters,change,vaults}){
 const key='echo.admin.gameplay-report.v1';
 const [saved,setSaved]=useState(()=>{try{return JSON.parse(localStorage.getItem(key))}catch{return null}});
 const [feedback,tell]=useState('');
 function save(){try{localStorage.setItem(key,JSON.stringify(filters));setSaved(filters);tell('Report filters saved on this browser.')}catch{tell('Browser storage is unavailable.')}}
 const field=(k,v)=>change({...filters,[k]:v});
 const inputs=[['platform','Platform',[['ios','iOS app'],['android','Android app'],['web','Browser'],['desktop','Desktop']]],['level','Vault',vaults.map((v,i)=>[i+1,v])],['mode','Difficulty',[[0,'Easy'],[1,'Normal'],[2,'Expert']]]];
 return <section className="panel report-controls"><form onSubmit={e=>{e.preventDefault();change({...filters,from:e.target.start.value,to:e.target.end.value,build:e.target.build.value})}}>
 <label>From (UTC)<input key={filters.from} name="start" type="date" defaultValue={filters.from} max={filters.to||new Date().toISOString().slice(0,10)}/></label>
 <label>Through (UTC)<input key={filters.to} name="end" type="date" defaultValue={filters.to} min={filters.from} max={new Date().toISOString().slice(0,10)}/></label>
 {inputs.map(([k,title,opts])=><label key={k}>{title}<select aria-label={title} value={filters[k]} onChange={e=>field(k,e.target.value)}><option value="">All</option>{opts.map(([v,name])=><option key={v} value={v}>{name}</option>)}</select></label>)}
 <label>Build<input name="build" type="number" min="1" max="999999" key={filters.build} defaultValue={filters.build} placeholder="All"/></label><button>Apply dates and build</button>
 </form><div className="quick-actions">{[7,30,90].map(n=><button key={n} onClick={()=>{const d=Math.floor(Date.now()/86400000);change({...filters,from:dateLabel(d-n+1),to:dateLabel(d)})}}>{n} days</button>)}<button onClick={save}>Save this view</button>{saved&&<button onClick={()=>change({...emptyFilters,...saved})}>Load saved view</button>}</div>{feedback&&<small role="status">{feedback}</small>}</section>;
}
function ActivityMap({level,zones,request}){
 const [map,setMap]=useState(null),[deck,setDeck]=useState(0),[metric,setMetric]=useState('hits'),[error,setError]=useState('');
 useEffect(()=>{let active=true;setMap(null);setDeck(0);setError('');
  request('layout',{level,layout:{edits:[]}}).then(r=>{if(active)setMap(r.map)}).catch(e=>{if(active)setError(e.message)});
  return ()=>{active=false};
 },[level,request]);
 const measures={hits:'Hits',visits:'Checkpoints',links:'Echo links',exits:'Exits'};
 const counts=new Map(zones.filter(z=>Number(z.level)===level).map(z=>[Number(z.zone),Number(z[metric])]));
 const peak=Math.max(1,...Array.from(counts,([i,n])=>i>=0?n:0));
 const label=i=>(i<0?'Airborne':'Deck '+(i+1))+' · '+(counts.get(i)||0)+' '+measures[metric].toLowerCase();
 const color=i=>{const n=counts.get(i)||0;return n===0?'#698094':n/peak>.66?'#ffae61':n/peak>.33?'#f3d987':'#85e9dc'};
 return <><p>Recorded deck numbers on the campaign layout. Warmer colors show more activity.</p><div className="desk-form"><label>Map measure<select value={metric} onChange={e=>setMetric(e.target.value)}>{Object.entries(measures).map(([k,t])=><option key={k} value={k}>{t}</option>)}</select></label>
 {map&&<label>Inspect a deck<select value={deck} onChange={e=>setDeck(Number(e.target.value))}><option value={-1}>Airborne</option>{map.decks.map((_,i)=><option key={i} value={i}>Deck {i+1}</option>)}</select></label>}</div>
 {error?<p role="alert">{error}</p>:map?<><VaultDiagram map={map} activity={{selected:deck,label,color}}/><p aria-live="polite">{label(deck)}</p></>:<p role="status">Loading vault map…</p>}</>;
}
export function Analytics({report:r,vaults,Table,request,level}){
 const [openDay,pick]=useState('');
 const current=k=>Number(r.totals.find(t=>t.kind===k)?.hits||0);
 const first=Date.parse(r.from)/86400000,last=Date.parse(r.to)/86400000;
 const days=Array.from({length:last-first+1},(_,i)=>r.days.find(x=>Number(x.day)===first+i)||{day:first+i,people:0,starts:0,clears:0});
 const max=Math.max(1,...days.map(x=>+x.starts),...days.map(x=>+x.clears));
 const line=k=>days.map((d,i)=>(days.length===1?50:100*i/(days.length-1))+','+(38-36*d[k]/max)).join(' ');
 const selected=days.find(d=>dateLabel(d.day)===openDay)||days.at(-1);
 return <div className="report-body"><div className="row"><small>{r.from} – {r.to} · UTC · Opted-in activity</small><button onClick={()=>csv(r,days)}>Export daily CSV</button></div>
 <div className="stats">{[['run_start','Run starts'],['clear','Vault clears'],['hit','Hits'],['echo_link','Echo links']].map(([k,label])=>{const prev=Number(r.previous.find(t=>t.kind===k)?.hits||0),delta=current(k)-prev;return <section className="panel stat" key={k}><span>{label}</span><strong>{current(k).toLocaleString()}</strong><small>{delta>0?'+':''}{delta} vs previous period</small></section>})}</div>
 <div className="grid"><section className="panel"><h2>Vault activity</h2>{r.days.length?<><svg className="trend" viewBox="0 0 100 40" preserveAspectRatio="none" role="img" aria-label="Run starts and clears by UTC day"><polyline points={line('starts')}/><polyline points={line('clears')}/></svg>
 <label>Inspect a day<select value={dateLabel(selected.day)} onChange={e=>pick(e.target.value)}>{days.map(d=><option key={d.day}>{dateLabel(d.day)}</option>)}</select></label><p>{selected.starts} starts · {selected.clears} clears · {selected.people} active players or devices</p></>:<p>No shared runs match these filters.</p>}</section>
 <section className="panel"><h2>Returning players</h2><p>Players who started another run exactly 1, 7 or 30 days after their first observed run. Only full days count.</p>
 {r.retention.map(h=><div className="kv" key={h.horizon}>Day {h.horizon}<b>{+h.eligible?Math.round(h.returned/h.eligible*100)+'% · '+h.returned+'/'+h.eligible:'No eligible cohort'}</b></div>)}</section>
 <section className="panel"><h2>Onboarding</h2><p>Distinct players or devices sharing each step during this period.</p>{['welcome','choose_guest','choose_google','registered'].map(k=><div className="kv" key={k}>{names[k]}<b>{r.totals.find(t=>t.kind===k)?.people||0}</b></div>)}</section>
 <section className="panel"><h2>Run outcomes</h2>{['run_start','checkpoint','echo_link','hit','clear','fail','leave'].map(k=><div className="kv" key={k}>{names[k]}<b>{current(k)}</b></div>)}</section></div>
 <section className="panel"><h2>Frame timing</h2><p>Foreground play only. A late frame took over 1.5 times its target interval.</p><Table titles={['Platform','Build','Target','Measured FPS','Late frames','Samples']}>{r.performance.map(s=><tr key={s.platform+'-'+s.build+'-'+s.target}><td>{s.platform}</td><td>{s.build}</td><td>{s.target} fps</td><td>{s.fps}</td><td>{s.late}%</td><td>{s.samples}</td></tr>)}</Table></section>
 {level && chapters[level-1] && <section className="panel"><h2>{chapters[level-1].name} · Passage activity</h2>
 <p>{chapters[level-1].district} · {chapters[level-1].par}s target. Counts are events from opted-in runs. A dash means no events were received.</p>
 <Table titles={['Passage','Objective','Hazard','Power','Entries','Clears','Hits','High routes','Relics']}>
 {chapters[level-1].rooms.map((b,i)=>{
 const z=r.zones.find(row=>+row.level===+level && +row.zone===65+i);
 return <tr key={b.id}><td>{b.id} · {b.name}</td><td>{b.seal?'Seal '+b.seal+' · ':''}{b.task}</td><td>{b.risk}</td><td>{b.power||'None'}</td>
 {['entries','finishes','hits','shortcuts','relics'].map(k=><td key={k}>{z?.[k]??'—'}</td>)}</tr>;
 })}</Table></section>}
 <section className="panel"><h2>Vault and deck activity</h2>{level?<ActivityMap level={Number(level)} zones={r.zones} request={request}/>:<p>Select a vault above to inspect its deck map.</p>}<Table titles={['Vault','Deck','Hits','Exits','Checkpoints','Echo links']}>{r.zones.filter(z=>+z.zone<65).map(z=><tr key={z.level+'-'+z.zone}><td>{vaults[z.level-1]}</td><td>{z.zone<0?'Airborne':z.zone+1}</td><td>{z.hits}</td><td>{z.exits}</td><td>{z.visits}</td><td>{z.links}</td></tr>)}</Table></section></div>;
}
export function PlayerHistory({id,allowCoins,request,close,removed,changed,expire,Table,stamp}){
 const ref=useRef(null),[data,show]=useState(null),[error,fail]=useState(''),[paging,page]=useState(false);
 const load=()=>request('player?id='+encodeURIComponent(id));
 async function refresh(){fail('');try{show(await load());changed();}catch(e){if(e.status===401)expire();else fail(e.message);}}
 async function older(){
   const cursor=data?.nextHistory;if(!cursor||paging)return;
   page(true);fail('');
   try{
     const result=await request('player-history?'+new URLSearchParams({id,cursor}));
     show(current=>current?.nextHistory===cursor?{...current,history:[...current.history,...result.history],nextHistory:result.nextHistory}:current);
   }catch(e){if(e.status===401)expire();else fail(e.message);}finally{page(false);}
 }
 useEffect(()=>{
   const opener=document.activeElement,dialog=ref.current;dialog.showModal();let mounted=true;
   load().then(d=>{if(mounted)show(d)}).catch(e=>{if(mounted){if(e.status===401)expire();else fail(e.message)}});
   return ()=>{mounted=false;dialog.close();if(opener?.isConnected)opener.focus({preventScroll:true})};
 },[id]);
 return <dialog ref={ref} className="player-detail" onCancel={close} aria-labelledby="player-heading"><div className="row"><h2 id="player-heading">{data?.player.name||'Player profile'}</h2><button autoFocus onClick={close}>Close</button></div>
 {error&&<div><p role="alert">{error}</p><button onClick={refresh}>Reload profile</button></div>}{!data&&!error&&<p role="status">Loading player activity…</p>}{data&&<>
 <AccountControls data={data} manage={allowCoins} request={request} refresh={refresh} expire={expire} removed={removed} stamp={stamp}/>
 <PlayerProgress data={data} Table={Table} stamp={stamp}/>
 <h3>Gameplay timeline</h3><p>Recorded activity from devices where the player enabled gameplay analytics.</p><Table titles={['Time','Event','Vault','Platform','Build']}>{data.history.map((e,i)=><tr key={i}><td>{stamp(e.occurred)}</td><td>{names[e.kind]}</td><td>{e.level||'—'}</td><td>{e.platform}</td><td>{e.build}</td></tr>)}</Table>
 {data.nextHistory&&<button disabled={paging} onClick={older}>{paging?'Loading activity…':'Show older activity'}</button>}
 <SupportAccess id={id} history={data.support} request={request} expire={expire} allow={allowCoins && !!data.player.google}/><SupportCoins id={id} wallet={data.wallet} request={request} allow={allowCoins} expire={expire}/><h3>Moderation history</h3>{data.moderation.length?data.moderation.map((m,i)=><p key={i}>{stamp(m.atTime)} · {m.hidden?'Hidden':'Restored'} · {m.reason}</p>):<p>No moderation actions recorded.</p>}</>}</dialog>;
}
