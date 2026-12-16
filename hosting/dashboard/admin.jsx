import React,{useState,useEffect,useRef} from 'react';
import {Health} from './health.jsx';
import Arena from './arena.jsx';
import Tournaments from './tournaments.jsx';
import {Economy} from './economy.jsx';
import ContentDesk from './content.jsx';
import {Analytics,AnalyticsFilters,emptyFilters,Services,PlayerHistory} from './operations.jsx';
import {createRoot} from 'react-dom/client';

const vaults=['Skyline Relay','Neon Junction','Central Station','Molten Vault','Frozen Circuit','Gearworks','Shadow District','Reactor Depths','Sky Fortress','Chrono Core',
'First Dive','Pearl Arcade','Blue Grotto','Bell Tower','Sunken Tram','Whale Passage','Coral Crown','Undertow','Mirror Reef','Leviathan Lock',
'First Shift','Copper Run','Smelter Row','Counterweight','Casting Line','Furnace Choir','Magnet Yard','Blacksteel Bend','The Crucible','Heart of Brass',
'Seedling Steps','Kite House','Tea Lanterns','Lotus Crossing','Silk Canopy','Hanging Market','Wind Chimes','Glass Orchard','Rookery','Temple of Wind',
'Blue Hour','Moon Dial','Orbit Rail','Mirror Clock','North Star','Eventide','Twin Eclipse','Broken Minute','Nightfall Spire','The Last Sunrise'];
const sections=[['Monitor',['overview','analytics','service-health']],['Manage',['content','tournaments','arena','economy','board']],['Player support',['players','reports']],['Administration',['launch','audit']]];
const links={overview:'Overview',analytics:'Gameplay analytics',content:'Content studio',economy:'Coins & rewards',tournaments:'Tournaments',arena:'Multiplayer arena','service-health':'Service health',players:'Players',board:'Rankings',reports:'Reports',launch:'Launch policy',audit:'Activity log'};
const paths={
 'service-health':'M2 13h5l3-8 4 15 3-8h5',
 arena:'M4 20 19 5 M13 5h6v6 M4 4l6 6 M14 14l6 6 M14 20h6v-6',
 tournaments:'M6 3h12v6a6 6 0 0 1-12 0z M11 15v5 M6 21h12',
 economy:'M12 2l8 6v8l-8 6-8-6V8z M8 12h8',
 content:'M3 5h7l2 2h9v13H3z M7 12h10 M7 16h7',
 analytics:'M3 3v17h18 M6 15l4-6 4 3 6-8',
 launch:'M4 6h16M4 12h16M4 18h16M8 4v4M15 10v4M10 16v4',
 reports:'M12 3 3 7v6q1 5 9 9 8-4 9-9V7zM12 8v5M12 17h.1',
 overview:'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
 players:'M3 21v-2a6 6 0 0 1 12 0v2 M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8 M16 4a4 4 0 0 1 0 7 M18 14q4 1 4 6',
 board:'M3 21v-9h6v9 M9 21V4h6v17 M15 21V9h6v12 M2 21h20',
 audit:'M5 6a9 9 0 1 1-2 8 M5 2v5H1 M12 7v5l4 2',
 refresh:'M4 9a8 8 0 0 1 14-3l2 3 M20 4v5h-5 M20 15a8 8 0 0 1-14 3l-2-3 M4 20v-5h5',
 out:'M9 3H3v18h6 M10 12h12 M17 7l5 5-5 5',
 open:'M13 4h7v7 M20 4 10 14 M10 5H4v15h15v-6',
 save:'M4 16a6 6 0 0 1 3-11 7 7 0 0 1 13 5 4 4 0 0 1-1 8 M9 16l3 3 5-6',
 medal:'M7 3h10v7a5 5 0 0 1-10 0z M7 5H3q0 7 5 7 M17 5h4q0 7-5 7 M12 15v5 M7 21h10'
};
function Icon({name}){return <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={paths[name]}/></svg>}
const fmt=n=>new Intl.NumberFormat().format(n);
const stamp=n=>n?new Date(n*1000).toLocaleString(undefined,{year:'numeric',month:'short',day:'numeric',hour:'numeric',minute:'2-digit'}):'—';
const vault=i=>String(i).padStart(2,'0')+' · '+vaults[i-1];
async function request(path,body){
 const r=await fetch('/admin/data/'+path,{cache:'no-store',...(body?{method:'POST',headers:{'X-Echo-Admin':'1','Content-Type':'application/json'},body:JSON.stringify(body)}:{})});
 const messages={401:path==='login'?'Check your access key and use a fresh code.':'Your session has expired. Sign in again.',
   403:'Your role cannot perform this action.',404:'This record is no longer available.',409:'This record changed. Refresh and retry.',
   422:'Check the fields and try again.',429:'Too many requests. Wait a minute and retry.',503:'The service is temporarily unavailable. Try again shortly.'};
 if(!r.ok)throw Object.assign(Error(messages[r.status]||(r.status===400&&path.startsWith('analytics')?'Check your filters and select up to 90 days through today.':'The request could not be completed. Please retry.')),{status:r.status});
 if(body){
   const feedback={content:body.action==='draft'?'Draft saved.':body.action==='withdraw'?'Content withdrawn.':'Revision published.',
     'arena-prize':'Arena reward saved.',tournaments:'Tournament updated.',economy:'Reward settings saved.',launch:'Launch policy saved.',visibility:'Ranking visibility updated.',resolve:'Report reviewed.'};
   if(feedback[path])window.dispatchEvent(new CustomEvent('echo-admin-status',{detail:feedback[path]}));
 }
 if(r.status!==204)return r.json();
}
function Brand(){return <div className="brand"><img src="/icon.png" alt=""/><div>Echo Heist<small>Operations</small></div></div>}
function Access({onLogin}){
 const [error,fail]=useState(''),[wait,set]=useState(false),[backup,useBackup]=useState(false);
 const [mfa,requireCode]=useState(null),[attempt,retry]=useState(0);
 useEffect(()=>{let active=true;fail('');
   request('login').then(r=>{if(active)requireCode(r.mfaRequired)}).catch(e=>{if(active)fail(e.message)});
   return ()=>{active=false};
 },[attempt]);
 return <main className="entry"><form className="panel" onSubmit={async e=>{
   e.preventDefault();set(true);
   try{await request('login',{key:e.target.elements.secret.value.trim(),code:e.target.elements.code?.value.trim()||''});onLogin()}catch(err){fail(err.message)}finally{set(false)}
 }}>
  <Brand/><h1>Admin sign in</h1><label>Access key<input required autoFocus type="password" name="secret" autoComplete="current-password"/></label>
  {mfa===null?(error?<button type="button" onClick={()=>retry(n=>n+1)}>Retry sign-in settings</button>:<p role="status">Loading sign-in settings…</p>):mfa===false?<p>Key-only access. Authenticator setup is inactive.</p>:<>
  {mfa===true&&<p>{backup?'A recovery code can be used only once. It closes your other sessions.':'MFA required. Use your new access key and a fresh code from your authenticator.'}</p>}
  <label>{backup?'Single-use recovery code':'Authenticator code'}<input key={String(backup)} name="code" required={backup||mfa===true} type={backup?'password':'text'} inputMode={backup?'text':'numeric'} pattern={backup?'[A-Fa-f0-9]{20}':'[0-9]{6}'} maxLength={backup?20:6} autoComplete="one-time-code" placeholder={backup?'20 characters':'6 digits'}/></label>
  <button type="button" onClick={()=>{useBackup(!backup);fail('')}}>{backup?'Use authenticator':'Use a recovery code'}</button></>}
  {error&&<p role="alert">{error}</p>}<button className="primary" disabled={wait||mfa===null}>{wait?'Checking…':'Open dashboard'}</button>
  <a href="/">Go to the game <Icon name="launch"/></a>
 </form></main>
}
function SessionHistory({operator}){
 const [message,set]=useState('');
 const names={key:'Access key',authenticator:'Authenticator',recovery:'Recovery code used',revocation:'Other sessions closed'};
 return <section className="panel"><h2>My sign-ins</h2>
  <p>{operator.id} · {operator.mfa?'MFA enabled':'Key only'} · {operator.roles.join(', ')}</p>
  {operator.access.map((item,i)=><div className="kv" key={i}>{names[item.action]}<b>{stamp(item.occurred)}</b></div>)}
  <button onClick={async()=>{try{await request('revoke',{});set('Other sessions closed.')}catch(e){set(e.message)}}}>Sign out other devices</button>
  {message&&<p role="status">{message}</p>}</section>
}
function MailDelivery(){
 const [state,show]=useState(null),[busy,wait]=useState(false),[error,fail]=useState('');
 useEffect(()=>{let active=true;request('mail-test').then(r=>{if(active)show(r)}).catch(e=>{if(active)fail(e.message)});return ()=>{active=false}},[]);
 const last=state?.last;
 const labels={accepted:'Gmail accepted the message. Check the mailbox for this reference.',
   rejected:'Google rejected the test. After fixing the settings, wait one minute before retrying.',
   pending:'A test was started. Check its status before taking any further action.',
   unconfirmed:'Gmail acceptance is uncertain. Search the mailbox for this reference.'};
 async function action(send){
   if(busy)return;
   wait(true);fail('');
   try{show(await request('mail-test',send?{previous:last?.reference||null}:undefined));}
   catch(e){fail(e.status===401?'Sign in again to check delivery.':e.message);}
   finally{wait(false);}
 }
 return <section className="panel"><h2>Gmail delivery test</h2>
   <p>Send one reference to echoheist@cxsource.tech from the game mailbox.</p>
   {state&&!state.configured&&<p>Configure the Gmail sender in Hostinger and redeploy.</p>}
   {last&&<div role="status"><p><strong>{last.reference}</strong> · {stamp(last.started)}</p>
     <p>{labels[last.outcome]} {last.detail}</p></div>}
   {error&&<p role="alert">{error}</p>}
   {state?.configured&&(!last||last.outcome==='rejected')&&<button className="primary" disabled={busy} onClick={()=>action(true)}>{last?'Retry rejected test':'Send test email'}</button>}
   <button disabled={busy} onClick={()=>action(false)}>Check delivery status</button>
 </section>;
}
function Summary({data:d}){
 const activity=Array.from({length:7},(_,i)=>d.activity.find(a=>a.day===d.day-6+i)||{day:d.day-6+i,wins:0,runners:0});
 const max=Math.max(1,...activity.map(a=>a.runners));
 return <>
  <div className="stats">{[['Players',d.players,'players'],['Active accounts in 24h',d.active,'audit'],['Cloud saves',d.saves,'save'],['Verified records',d.records,'medal']].map(([name,value,icon])=><section className="panel stat" key={name}><span>{name}</span><Icon name={icon}/><strong>{fmt(value)}</strong></section>)}</div>
  <div className="grid">
   <section className="panel"><div className="row"><h2>Players setting records</h2><small>7 days · UTC</small></div>
    <div className="bars">{activity.map(a=><div className="bar" key={a.day}><span>{fmt(a.runners)}</span><div><svg viewBox="0 0 20 100" preserveAspectRatio="none" width="100%" height="100%" aria-hidden="true"><rect x="0" y={100-a.runners/max*100} width="20" height={a.runners/max*100}/></svg></div><small>{new Date(Date.UTC(2025,0,1+a.day)).toLocaleDateString('en',{weekday:'short',timeZone:'UTC'})}</small></div>)}</div>
    <p>Unique players who set a new personal best each day.</p>
   </section>
   <section className="panel special"><small>Daily Heist</small><h2>{vault(d.daily)}</h2><div className="route">{d.weekly.map(i=><b key={i}>{String(i).padStart(2,'0')}</b>)}</div><small>Weekly relay · 3 vaults</small></section>
   <section className="panel"><h2>Vault breakdown</h2><p>Players with a new record in the past 7 days</p>
   {vaults.map((v,i)=><div className="line" key={v}><span>{vault(i+1)}</span><meter min="0" max={Math.max(1,...d.vaults.map(x=>x.runners))} value={d.vaults.find(x=>x.level===i+1)?.runners||0}/><b>{d.vaults.find(x=>x.level===i+1)?.runners||0}</b></div>)}</section>
   <Services states={d.services}/>
   <SessionHistory operator={d.operator}/>
   {d.operator.mfa&&d.operator.roles.includes('security')&&<MailDelivery/>}
   <section className="panel"><h2>Service details</h2>{[['Crew friendships',d.friendships],['Open challenges',d.challenges],['Hidden from rankings',d.hidden],['Records from earlier rules',d.previousRecords],['Rules version',d.version],['Server',d.region]].map(([name,v])=><div className="kv" key={name}>{name}<b>{v}</b></div>)}</section>
  </div></>
}
function Table({titles,children}){return <div className="table" tabIndex="0" role="region" aria-label={titles.join(', ')}><table><thead><tr>{titles.map(t=><th scope="col" key={t}>{t}</th>)}</tr></thead><tbody>{children}</tbody></table>{!React.Children.count(children)&&<p className="empty">No matching records yet.</p>}</div>}
function Name({p}){return <div className="name"><b>{p.name||'Deleted player'}</b><code>{p.player||p.id}</code></div>}
function Moderation({p,close,done,expire}){
 const el=useRef(null),[err,fail]=useState(''),[busy,set]=useState(false);
 useEffect(()=>{const opener=document.activeElement,dialog=el.current;dialog.showModal();
   return ()=>{dialog.close();if(opener?.isConnected)opener.focus({preventScroll:true})};
 },[]);
 const action=p.hidden?'Restore rankings':'Hide from rankings';
 return <dialog ref={el} onCancel={close} aria-labelledby="moderation-heading"><form onSubmit={async e=>{
  e.preventDefault();set(true);
  try{await request('visibility',{id:p.id,hidden:!p.hidden,reason:e.target.elements.reason.value.trim()});done()}
  catch(ex){if(ex.status===401)expire();else fail(ex.message)}finally{set(false)}
 }}><h2 id="moderation-heading">{action}</h2><Name p={p}/><p>{p.hidden?'Show this player’s verified runs and ghosts again.':'Remove this player from public boards, ghosts and challenges. Their saved game stays intact.'}</p>
 <label>Reason for the activity log<input required minLength="3" maxLength="140" name="reason"/></label>{err&&<p role="alert">{err}</p>}
 <div className="row"><button type="button" onClick={close}>Cancel</button><button className="primary" disabled={busy}>{action}</button></div></form></dialog>
}
const markets={IN:'India',US:'United States',GB:'United Kingdom',CA:'Canada',AU:'Australia'};
const allowed={arena:['security','publisher','support','moderator','analyst'],'service-health':['analyst','security','publisher'],tournaments:['moderator','publisher','security'],economy:['publisher','security'],content:['publisher','security'],analytics:['analyst','publisher','security'],players:['support','moderator','security'],reports:['moderator','security'],audit:['moderator','security'],launch:['publisher','security']};
function Launch({data,services,reload,expire}){
 const {revision,...start}=data.current;
 const [plan,update]=useState(start),[reason,why]=useState(''),[error,fail]=useState(''),[saving,set]=useState(false);
 const setCountry=c=>{
   const removing=plan.countries.includes(c),overrides={...plan.overrides};
   if(removing)delete overrides[c];
   update({...plan,overrides,countries:removing?plan.countries.filter(x=>x!==c):[...plan.countries,c]});
 };
 const regional=(c,rule)=>update({...plan,overrides:{...plan.overrides,[c]:rule}});
 const change=key=>{
   const next={...plan,[key]:!plan[key]};
   if(!next.accounts){next.social=false;next.events=false}
   update(next);
 };
 return <div className="policy">
 <section className="panel"><small>Release safeguards · revision {revision}</small>
 <h2>{data.effective.accountAccess?data.effective.profileRelease?'Google profile access':'Verified adult access':'Private play'}</h2>
 <p>{data.effective.accountAccess?'Eligible markets: '+data.effective.countries.join(', ')+(data.effective.profileRelease?'. Registered Google players confirm their region. Their saved age is self-declared.':'. Only verified adults can connect.'):'Solo campaign is available. The Game availability panel shows guest registration and Google sign-in. This policy controls access to restricted competition and sharing.'} Ads and purchases remain disabled.</p>
 <p>Social features {data.effective.socialAccess?'on':'off'} · Online events {data.effective.eventAccess?'on':'off'}</p></section>
 <Services states={services}/>
 <form className="panel" onSubmit={async e=>{
  e.preventDefault();if(saving)return;set(true);fail('');
  try{await request('launch',{settings:plan,revision,reason});why('');reload()}
  catch(e){if(e.status===401)expire();else fail(e.message)}finally{set(false)}
 }}>
 <h2>Requested rollout</h2>
 <p>Current access method · {data.effective.profileRelease?'Google account with declared age and region':'Verified adult'}. Market approvals are managed separately from these controls.</p>
 <p>Saving a policy requires connected players to verify again. Public access cannot exceed approved markets or bypass age checks.</p>
 <fieldset><legend>Planned markets</legend>{data.markets.map(c=><label key={c}><input type="checkbox" checked={plan.countries.includes(c)} onChange={()=>setCountry(c)}/>{markets[c]||c}</label>)}</fieldset>
 <label>Minimum online age <select value={plan.minimumAge} onChange={e=>update({...plan,minimumAge:+e.target.value})}>{(data.effective.profileRelease?[13,14,15,16,17,18,19,20,21]:[18,19,20,21]).map(n=><option key={n} value={n}>{n}+</option>)}</select></label>
 <fieldset><legend>Online access</legend>{[['accounts','Accounts'],['social','Social and rankings'],['events','Online events']].map(([k,label])=><label key={k}><input type="checkbox" checked={plan[k]} disabled={k!=='accounts'&&!plan.accounts} onChange={()=>change(k)}/>{label}</label>)}</fieldset>
 <details><summary>Country restrictions</summary>
 <p>Only selected countries are listed. The higher age and stricter sharing rules apply. Global switches and release approvals take priority.</p>
 {plan.countries.map(c=>{
   const rule=plan.overrides?.[c]||{minimumAge:18,social:true,events:true};
   return <fieldset key={c}><legend>{markets[c]||c} · {data.effective.rules[c]?('Minimum '+data.effective.rules[c].minimumAge+'+'):'Paused'}</legend>
    <label>Age floor <select value={rule.minimumAge} onChange={e=>regional(c,{...rule,minimumAge:+e.target.value})}>{(data.effective.profileRelease?[13,14,15,16,17,18,19,20,21]:[18,19,20,21]).map(n=><option key={n} value={n}>{n}+</option>)}</select></label>
    {['social','events'].map(k=><label key={k}><input type="checkbox" checked={rule[k]} onChange={e=>regional(c,{...rule,[k]:e.target.checked})}/>Allow {k} when approved</label>)}
   </fieldset>;
 })}</details>
 <label>Reason for change<input placeholder="No player or contact details" required minLength="8" maxLength="140" value={reason} onChange={e=>why(e.target.value)}/></label>
 {error&&<p role="alert">{error}</p>}
 <button className="primary" disabled={saving||plan.accounts&&!plan.countries.length||reason.trim().length<8}>{saving?'Saving…':'Save policy'}</button>
 </form>
 <section className="panel list"><h2>Change history</h2><Table titles={['Revision','Date','Operator','Reason']}>{data.history.map(h=><tr key={h.revision}><td>{h.revision}</td><td>{stamp(h.changed_at)}</td><td>{h.operator_id}</td><td className="reason">{h.reason}</td></tr>)}</Table></section>
 </div>
}
function Reports({data,reload,expire}){
 const [item,choose]=useState(null),[error,fail]=useState(''),[saving,set]=useState(false);
 return <div className="policy">
 {item&&<form className="panel" onSubmit={async e=>{
   e.preventDefault();if(saving)return;const form=new FormData(e.currentTarget);set(true);
   try{await request('resolve',{ticket:item.ticket,status:form.get('status'),decision:form.get('decision')});choose(null);reload()}
   catch(e){if(e.status===401)expire();else fail(e.message)}finally{set(false)}
 }}>
  <h2>Review report #{item.ticket}</h2><p>{item.subject||'Deleted account'} · {item.category}. Record the outcome after reviewing evidence. Closing a report does not change the player’s visibility.</p>
  <select name="status" aria-label="Decision" required defaultValue=""><option value="" disabled>Choose outcome</option><option value="actioned">Action taken</option><option value="dismissed">No action warranted</option></select>
  <label>Review note<input name="decision" minLength="8" maxLength="140" required placeholder="Reason without personal information"/></label>
  {error&&<p role="alert">{error}</p>}
  <div className="row"><button type="button" onClick={()=>choose(null)}>Cancel</button><button disabled={saving} className="primary">Close report</button></div>
 </form>}
 <section className="panel list"><Table titles={['Ticket','Date','Player ID','Category','Review']}>{data.rows.map(row=><tr key={row.ticket}><td>#{row.ticket}</td><td>{stamp(row.submitted)}</td><td><code>{row.subject||'Removed'}</code></td><td>{row.category}</td><td>{row.status==='open'?<button disabled={!!item} onClick={()=>{choose(row);fail('')}}>Review</button>:<details><summary>{row.status} · {row.reviewer}</summary><p>{row.decision||'No review note recorded.'}</p><small>{stamp(row.reviewed)}</small></details>}</td></tr>)}</Table>
 </section></div>
}
function App(){
 const [page,nav]=useState('overview'),[auth,sign]=useState(null),[data,put]=useState(null),[failure,fail]=useState('');
 const [tick,refresh]=useState(0),[term,search]=useState(''),[offset,move]=useState(0),[player,select]=useState(null);
 const [type,setType]=useState(''),[status,setStatus]=useState(''),[feedback,notice]=useState(''),[pending,loading]=useState(false);
 useEffect(()=>{const success=e=>notice(e.detail);window.addEventListener('echo-admin-status',success);return ()=>window.removeEventListener('echo-admin-status',success)},[]);
 useEffect(()=>{if(feedback){const timer=setTimeout(()=>notice(''),6000);return ()=>clearTimeout(timer)}},[feedback]);
 const [arena,filterArena]=useState({q:'',level:0,offset:0});
 const [auditArea,setAuditArea]=useState('all');
 const [recordVersion,chooseVersion]=useState('');
 const [kind,category]=useState('campaign'),[level,stage]=useState(1),[mode,difficulty]=useState(1),[sort,order]=useState('points');
 const [tournament,selectTournament]=useState('');
 const [content,selectContent]=useState('');
 const [filters,setFilters]=useState(emptyFilters),[profile,inspect]=useState(null);
 const reload=()=>refresh(i=>i+1);
 useEffect(()=>{if(!['analytics','service-health'].includes(page)||!auth)return;const t=setInterval(()=>{if(!document.hidden)refresh(i=>i+1)},60000);return ()=>clearInterval(t)},[page,auth]);
 const route=page==='arena'?'arena?'+new URLSearchParams(arena):page==='audit'?'audit?area='+auditArea:page==='tournaments'?'tournaments'+(tournament?'?id='+encodeURIComponent(tournament):''):page==='content'?'content'+(content?'?id='+encodeURIComponent(content):''):page==='analytics'?'analytics?'+new URLSearchParams(Object.entries(filters).filter(([,v])=>v!=='')):page==='players'?'players?'+new URLSearchParams({q:term,offset,type,status}):page==='board'?'board?'+new URLSearchParams({kind,version:recordVersion,level:kind==='daily'?data?.summary?.daily||1:level,mode:kind==='campaign'?mode:1,sort}):page;
 useEffect(()=>{
  if(auth===false)return;
  let live=true;
  fail('');loading(true);
  const handle=setTimeout(async()=>{
   try{
    const cached=page!=='overview' && data?.tick===tick && Date.now()-data.fetched<30000;
    const summary=cached?data.summary:await request('overview');
    if(!live)return;
    const result=page==='overview'?summary:await request(page==='board'&&kind==='daily'?route.replace(/level=\d+/,'level='+summary.daily):route);
    if(live){sign(true);put({summary,result,route,tick,fetched:cached?data.fetched:Date.now()})}
   }catch(err){if(!live)return;if(err.status===401)expire();else fail(err.message)}finally{if(live)loading(false)}
  },page==='players'?180:0);
  return ()=>{live=false;clearTimeout(handle)};
 },[route,tick,auth===false]);
 function expire(){filterArena({q:'',level:0,offset:0});sign(false);put(null);select(null);inspect(null);nav('overview');search('');move(0);setType('');setStatus('');notice('')}
 if(auth===false)return <Access onLogin={()=>{sign(true);reload()}}/>;
 const d=data?.route===route?data.result:null;
 const canModerate=data?.summary.operator.roles.some(role=>['moderator','security'].includes(role));
 const available=key=>!allowed[key]||allowed[key].some(r=>data?.summary.operator?.roles.includes(r));
 function navigate(key){nav(key);notice('');}
 return <div className="app"><a className="skip-link" href="#workspace">Skip to dashboard content</a><aside><Brand/><nav aria-label="Operations navigation">{sections.map(([group,keys])=>{const visible=keys.filter(available);return visible.length>0&&<div className="nav-section" key={group}><small>{group}</small>{visible.map(key=><button key={key} aria-current={page===key?'page':undefined} onClick={()=>navigate(key)}><Icon name={key}/><span>{links[key]}</span></button>)}</div>})}</nav>
  <label className="mobile-section">Dashboard section<select value={page} onChange={e=>navigate(e.target.value)}>{sections.map(([group,keys])=>keys.some(available)&&<optgroup key={group} label={group}>{keys.filter(available).map(k=><option key={k} value={k}>{links[k]}</option>)}</optgroup>)}</select></label>
  <a href="/" target="_blank" rel="noreferrer"><Icon name="open"/>Open game</a>
  <button onClick={async()=>{try{await request('logout',{});expire()}catch(e){if(e.status===401)expire();else fail(e.message)}}}><Icon name="out"/>Sign out</button></aside>
 <main id="workspace" tabIndex="-1"><header><div><small>{data?.summary.region==='127.0.0.1'?'Local · Test data':data?.summary.region||'Echo Heist'}</small><h1>{links[page]}</h1></div><div className="row"><small>{data&&stamp(data.summary.date)}</small><button aria-label="Refresh" title="Refresh current view" disabled={pending} onClick={reload}><Icon name="refresh"/></button></div></header>
 {feedback&&<div className="notice" role="status">{feedback}</div>}
 {failure&&<p role="alert">{failure}</p>}
 {page==='analytics'&&<AnalyticsFilters filters={filters} change={setFilters} vaults={vaults}/>}
 {page==='players'&&<div className="tools player-filters"><label>Search players<input type="search" maxLength="64" placeholder="Game username or player ID" value={term} onChange={e=>{search(e.target.value);move(0)}}/></label><label>Account type<select value={type} onChange={e=>{setType(e.target.value);move(0)}}><option value="">All account types</option>{['Guest','Google','Apple','Email'].map(t=><option key={t}>{t}</option>)}</select></label><label>Account status<select value={status} onChange={e=>{setStatus(e.target.value);move(0)}}><option value="">All statuses</option><option value="active">Active</option><option value="suspended">Suspended</option></select></label></div>}
 {page==='board'&&<div className="tools">
 <select aria-label="Rules version" value={recordVersion} onChange={e=>chooseVersion(e.target.value)}><option value="">Current rules</option>{(data?.result?.versions||[]).filter(v=>v!==data?.summary?.version).map(v=><option key={v} value={v}>Rules v{v}</option>)}</select>
 <select aria-label="Competition" value={kind} onChange={e=>category(e.target.value)}><option value="campaign">Campaign</option><option value="daily">Daily Heist</option><option value="weekly">Weekly relay</option></select>
 {kind==='campaign'&&<><select aria-label="Vault" value={level} onChange={e=>stage(+e.target.value)}>{vaults.map((v,i)=><option key={v} value={i+1}>{vault(i+1)}</option>)}</select>
 <select aria-label="Difficulty" value={mode} onChange={e=>difficulty(+e.target.value)}>{['Easy','Normal','Expert'].map((v,i)=><option key={v} value={i}>{v}</option>)}</select></>}
 <select aria-label="Sort" value={sort} onChange={e=>order(e.target.value)}><option value="points">Best score</option><option value="time">Fastest time</option></select></div>}
 {!d&&!failure&&<p role="status">Loading…</p>}
 {d&&page==='overview'&&<Summary data={d}/>}
 {d&&page==='arena'&&<Arena data={d} filters={arena} change={filterArena} request={request} reload={reload} expire={expire} roles={data.summary.operator.roles} vaults={vaults} Table={Table} stamp={stamp}/>}
 {d&&page==='tournaments'&&<Tournaments key={tournament+'-'+(d.events.find(e=>e.id===tournament)?.revision||0)} data={d} selected={tournament} select={selectTournament} request={request} reload={reload} expire={expire} roles={data.summary.operator.roles} vaults={vaults} Table={Table}/>}
 {d&&page==='service-health'&&<Health data={d} Table={Table}/>}
 {d&&page==='economy'&&<Economy data={d} request={request} reload={reload} expire={expire}/>}
 {d&&page==='content'&&<ContentDesk key={(content||'new')+'-'+(d.rows.find(x=>x.id===content)?.revision||0)+'-'+(d.rows.find(x=>x.id===content)?.live||0)} data={d} selected={content} select={selectContent} request={request} reload={reload} expire={expire} vaults={vaults}/>}
 {d&&page==='analytics'&&<Analytics report={d} vaults={vaults} Table={Table} request={request} level={filters.level}/>}
 {d&&page==='reports'&&<Reports data={d} reload={reload} expire={expire}/>}
 {d&&page==='launch'&&<Launch data={d} services={data.summary.services} key={d.current.revision} reload={reload} expire={expire}/>}
 {d&&page==='players'&&<section className="panel list"><Table titles={['Player','Account','Status','Last active','Records','Rankings']}>{d.rows.map(p=><tr key={p.id}><td><button className="player-link" onClick={()=>inspect(p.id)}><Name p={p}/></button></td><td>{p.accountType}</td><td>{p.suspended?'Suspended':'Active'}</td><td>{stamp(p.lastSeen)}</td><td>{p.records}</td><td>{canModerate?<button title={p.hidden?'Restore ranking visibility':'Hide from rankings'} onClick={()=>select(p)}>{p.hidden?'Restore':'Hide'}</button>:(p.hidden?'Hidden':'Visible')}</td></tr>)}</Table>
 <div className="pager"><button disabled={!offset} onClick={()=>move(offset-20)}>Previous</button><span>Page {offset/20+1}</span><button disabled={!d.more} onClick={()=>move(offset+20)}>Next</button></div></section>}
 {d&&page==='board'&&<section className="panel list"><Table titles={['Rank','Player','Score','Time']}>{d.rows.map((p,i)=><tr key={p.id}><td>#{i+1}</td><td><Name p={p}/></td><td>{fmt(p.points)}</td><td>{(p.ms/1000).toFixed(3)}s</td></tr>)}</Table></section>}
 {page==='audit'&&<label>Activity type<select aria-label="Activity type" value={auditArea} onChange={e=>setAuditArea(e.target.value)}><option value="all">All activity</option>{(d?.available||[auditArea]).filter(k=>k!=='all').map(k=><option key={k} value={k}>{k}</option>)}</select></label>}
 {d&&page==='audit'&&<section className="panel list"><Table titles={['Date','Area','Subject','Operator','Action','Reason']}>{d.rows.map((p,i)=><tr key={i}><td>{stamp(p.at_time)}</td><td>{p.area}</td><td>{p.subject}</td><td>{p.actor}</td><td>{p.action}</td><td className="reason">{p.detail}</td></tr>)}</Table></section>}
 {profile&&<PlayerHistory key={profile} id={profile} allowCoins={data.summary.operator.roles.includes('security')} request={request} close={()=>inspect(null)} changed={reload} removed={()=>{inspect(null);move(0);reload();notice('Player account permanently deleted.')}} expire={expire} Table={Table} stamp={stamp}/>}
 {player&&<Moderation p={player} close={()=>select(null)} done={()=>{select(null);reload()}} expire={expire}/>}
 </main></div>
}
createRoot(document.getElementById('root')).render(<App/>);
