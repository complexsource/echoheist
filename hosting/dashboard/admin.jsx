import React,{useState,useEffect,useRef} from 'react';
import {createRoot} from 'react-dom/client';

const vaults=['Skyline Relay','Neon Junction','Central Station','Molten Vault','Frozen Circuit','Gearworks','Shadow District','Reactor Depths','Sky Fortress','Chrono Core'];
const links={overview:'Overview',players:'Players',board:'Rankings',audit:'Activity log'};
const paths={
 overview:'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
 players:'M3 21v-2a6 6 0 0 1 12 0v2 M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8 M16 4a4 4 0 0 1 0 7 M18 14q4 1 4 6',
 board:'M3 21v-9h6v9 M9 21V4h6v17 M15 21V9h6v12 M2 21h20',
 audit:'M5 6a9 9 0 1 1-2 8 M5 2v5H1 M12 7v5l4 2',
 refresh:'M4 9a8 8 0 0 1 14-3l2 3 M20 4v5h-5 M20 15a8 8 0 0 1-14 3l-2-3 M4 20v-5h5',
 out:'M9 3H3v18h6 M10 12h12 M17 7l5 5-5 5',
 launch:'M13 4h7v7 M20 4 10 14 M10 5H4v15h15v-6',
 save:'M4 16a6 6 0 0 1 3-11 7 7 0 0 1 13 5 4 4 0 0 1-1 8 M9 16l3 3 5-6',
 medal:'M7 3h10v7a5 5 0 0 1-10 0z M7 5H3q0 7 5 7 M17 5h4q0 7-5 7 M12 15v5 M7 21h10'
};
function Icon({name}){return <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={paths[name]}/></svg>}
const fmt=n=>new Intl.NumberFormat().format(n);
const stamp=n=>n?new Date(n*1000).toLocaleString(undefined,{month:'short',day:'numeric',hour:'numeric',minute:'2-digit'}):'—';
const vault=i=>String(i).padStart(2,'0')+' · '+vaults[i-1];
async function request(path,body){
 const r=await fetch('/admin/data/'+path,{cache:'no-store',...(body?{method:'POST',headers:{'X-Echo-Admin':'1','Content-Type':'application/json'},body:JSON.stringify(body)}:{})});
 if(!r.ok)throw Object.assign(Error(r.status===429?'Too many requests. Wait a minute and retry.':r.status===401?'Check your access key.':r.status===409?'This record changed. Refresh and retry.':'Unable to reach the service. Please retry.'),{status:r.status});
 if(r.status!==204)return r.json();
}
function Brand(){return <div className="brand"><img src="/icon.png" alt=""/><div>Echo Heist<small>Operations</small></div></div>}
function Access({onLogin}){
 const [error,fail]=useState(''),[wait,set]=useState(false);
 return <main className="entry"><form className="panel" onSubmit={async e=>{
   e.preventDefault();set(true);
   try{await request('login',{key:e.target.elements.secret.value.trim()});onLogin()}catch(err){fail(err.message)}finally{set(false)}
 }}>
  <Brand/><h1>Admin sign in</h1><label>Access key<input required autoFocus type="password" name="secret" autoComplete="current-password"/></label>
  {error&&<p role="alert">{error}</p>}<button className="primary" disabled={wait}>{wait?'Checking…':'Open dashboard'}</button>
  <a href="/">Go to the game <Icon name="launch"/></a>
 </form></main>
}
function Summary({data:d}){
 const activity=Array.from({length:7},(_,i)=>d.activity.find(a=>a.day===d.day-6+i)||{day:d.day-6+i,wins:0,runners:0});
 const max=Math.max(1,...activity.map(a=>a.runners));
 return <>
  <div className="stats">{[['Players',d.players,'players'],['Active in 24h',d.active,'audit'],['Cloud saves',d.saves,'save'],['Verified records',d.records,'medal']].map(([name,value,icon])=><section className="panel stat" key={name}><span>{name}</span><Icon name={icon}/><strong>{fmt(value)}</strong></section>)}</div>
  <div className="grid">
   <section className="panel"><div className="row"><h2>Players setting records</h2><small>7 days · UTC</small></div>
    <div className="bars">{activity.map(a=><div className="bar" key={a.day}><span>{fmt(a.runners)}</span><div><svg viewBox="0 0 20 100" preserveAspectRatio="none" width="100%" height="100%" aria-hidden="true"><rect x="0" y={100-a.runners/max*100} width="20" height={a.runners/max*100}/></svg></div><small>{new Date(Date.UTC(2025,0,1+a.day)).toLocaleDateString('en',{weekday:'short',timeZone:'UTC'})}</small></div>)}</div>
    <p>Unique players who set a new personal best each day.</p>
   </section>
   <section className="panel special"><small>Daily Heist</small><h2>{vault(d.daily)}</h2><div className="route">{d.weekly.map(i=><b key={i}>{String(i).padStart(2,'0')}</b>)}</div><small>Weekly relay · 3 vaults</small></section>
   <section className="panel"><h2>Vault breakdown</h2><p>Players with a new record in the past 7 days</p>
   {vaults.map((v,i)=><div className="line" key={v}><span>{vault(i+1)}</span><meter min="0" max={Math.max(1,...d.vaults.map(x=>x.runners))} value={d.vaults.find(x=>x.level===i+1)?.runners||0}/><b>{d.vaults.find(x=>x.level===i+1)?.runners||0}</b></div>)}</section>
   <section className="panel"><h2>Service details</h2>{[['Crew friendships',d.friendships],['Open challenges',d.challenges],['Hidden from rankings',d.hidden],['Rules version',d.version],['Server',d.region]].map(([name,v])=><div className="kv" key={name}>{name}<b>{v}</b></div>)}</section>
  </div></>
}
function Table({titles,children}){return <div className="table"><table><thead><tr>{titles.map(t=><th key={t}>{t}</th>)}</tr></thead><tbody>{children}</tbody></table>{!children.length&&<p className="empty">No matching records yet.</p>}</div>}
function Name({p}){return <div className="name"><b>{p.name||'Deleted player'}</b><code>{p.player||p.id}</code></div>}
function Moderation({p,close,done,expire}){
 const el=useRef(null),[err,fail]=useState(''),[busy,set]=useState(false);
 useEffect(()=>{el.current.showModal()},[]);
 const action=p.hidden?'Restore rankings':'Hide from rankings';
 return <dialog ref={el} onCancel={close}><form onSubmit={async e=>{
  e.preventDefault();set(true);
  try{await request('visibility',{id:p.id,hidden:!p.hidden,reason:e.target.elements.reason.value.trim()});done()}
  catch(ex){if(ex.status===401)expire();else fail(ex.message)}finally{set(false)}
 }}><h2>{action}</h2><Name p={p}/><p>{p.hidden?'Show this player’s verified runs and ghosts again.':'Remove this player from public boards, ghosts and challenges. Their saved game stays intact.'}</p>
 <label>Reason for the activity log<input required minLength="3" maxLength="140" name="reason"/></label>{err&&<p role="alert">{err}</p>}
 <div className="row"><button type="button" onClick={close}>Cancel</button><button className="primary" disabled={busy}>{action}</button></div></form></dialog>
}
function App(){
 const [page,nav]=useState('overview'),[auth,sign]=useState(null),[data,put]=useState(null),[failure,fail]=useState('');
 const [tick,refresh]=useState(0),[term,search]=useState(''),[offset,move]=useState(0),[player,select]=useState(null);
 const [kind,category]=useState('campaign'),[level,stage]=useState(1),[mode,difficulty]=useState(1),[sort,order]=useState('points');
 const reload=()=>refresh(i=>i+1);
 const route=page==='players'?'players?'+new URLSearchParams({q:term,offset}):page==='board'?'board?'+new URLSearchParams({kind,level:kind==='daily'?data?.summary?.daily||1:level,mode:kind==='campaign'?mode:1,sort}):page;
 useEffect(()=>{
  if(auth===false)return;
  let live=true;
  fail('');
  const handle=setTimeout(async()=>{
   try{
    const summary=await request('overview');
    if(!live)return;
    const result=page==='overview'?summary:await request(page==='board'&&kind==='daily'?route.replace(/level=\d+/,'level='+summary.daily):route);
    if(live){sign(true);put({summary,result,route})}
   }catch(err){if(!live)return;if(err.status===401){sign(false);put(null)}else fail(err.message)}
  },page==='players'?180:0);
  return ()=>{live=false;clearTimeout(handle)};
 },[route,tick,auth===false]);
 function expire(){sign(false);put(null);select(null);nav('overview');search('');move(0)}
 if(auth===false)return <Access onLogin={()=>{sign(true);reload()}}/>;
 const d=data?.route===route?data.result:null;
 return <div className="app"><aside><Brand/><nav>{Object.entries(links).map(([key,text])=><button key={key} aria-current={page===key?'page':undefined} onClick={()=>nav(key)}><Icon name={key}/>{text}</button>)}</nav>
  <a href="/" target="_blank" rel="noreferrer"><Icon name="launch"/>Open game</a>
  <button onClick={async()=>{try{await request('logout',{});expire()}catch(e){if(e.status===401)expire();else fail(e.message)}}}><Icon name="out"/>Sign out</button></aside>
 <main><header><div><small>{data?.summary.region==='127.0.0.1'?'Local · Test data':data?.summary.region||'Echo Heist'}</small><h1>{links[page]}</h1></div><div className="row"><small>{data&&stamp(data.summary.date)}</small><button aria-label="Refresh" onClick={reload}><Icon name="refresh"/></button></div></header>
 {failure&&<p role="alert">{failure}</p>}
 {page==='players'&&<div className="tools"><input placeholder="Find a player by name or ID" aria-label="Search players" value={term} onChange={e=>{search(e.target.value);move(0)}}/></div>}
 {page==='board'&&<div className="tools">
 <select aria-label="Competition" value={kind} onChange={e=>category(e.target.value)}><option value="campaign">Campaign</option><option value="daily">Daily Heist</option><option value="weekly">Weekly relay</option></select>
 {kind==='campaign'&&<><select aria-label="Vault" value={level} onChange={e=>stage(+e.target.value)}>{vaults.map((v,i)=><option key={v} value={i+1}>{vault(i+1)}</option>)}</select>
 <select aria-label="Difficulty" value={mode} onChange={e=>difficulty(+e.target.value)}>{['Relaxed','Normal','Expert'].map((v,i)=><option key={v} value={i}>{v}</option>)}</select></>}
 <select aria-label="Sort" value={sort} onChange={e=>order(e.target.value)}><option value="points">Best score</option><option value="time">Fastest time</option></select></div>}
 {!d&&!failure&&<p role="status">Loading…</p>}
 {d&&page==='overview'&&<Summary data={d}/>}
 {d&&page==='players'&&<section className="panel list"><Table titles={['Player','Last active','Save revision','Records','Rankings','Manage']}>{d.rows.map(p=><tr key={p.id}><td><Name p={p}/></td><td>{stamp(p.lastSeen)}</td><td>{p.rev||'—'}</td><td>{p.records}</td><td>{p.hidden?'Hidden':'Visible'}</td><td><button onClick={()=>select(p)}>{p.hidden?'Restore':'Hide'}</button></td></tr>)}</Table>
 <div className="pager"><button disabled={!offset} onClick={()=>move(offset-20)}>Previous</button><span>Page {offset/20+1}</span><button disabled={!d.more} onClick={()=>move(offset+20)}>Next</button></div></section>}
 {d&&page==='board'&&<section className="panel list"><Table titles={['Rank','Player','Score','Time']}>{d.rows.map((p,i)=><tr key={p.id}><td>#{i+1}</td><td><Name p={p}/></td><td>{fmt(p.points)}</td><td>{(p.ms/1000).toFixed(3)}s</td></tr>)}</Table></section>}
 {d&&page==='audit'&&<section className="panel list"><Table titles={['Date','Player','Action','Reason']}>{d.rows.map(p=><tr key={p.seq}><td>{stamp(p.atTime)}</td><td><Name p={p}/></td><td>{p.hidden?'Hidden':'Restored'}</td><td className="reason">{p.reason}</td></tr>)}</Table></section>}
 {player&&<Moderation p={player} close={()=>select(null)} done={()=>{select(null);reload()}} expire={expire}/>}
 </main></div>
}
createRoot(document.getElementById('root')).render(<App/>);
