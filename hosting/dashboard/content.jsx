import {Course,Outfit,newCourse} from './course.jsx';
import {DistrictEditor,LayoutEditor} from './layout.jsx';
import React,{useState} from 'react';

const seconds=()=>Math.floor(Date.now()/1000);
const toInput=t=>new Date(t*1000).toISOString().slice(0,16);
const fromInput=s=>Math.floor(Date.parse(s+'Z')/1000);
const blank=()=>({kind:'news',level:0,platform:'all',minBuild:24,start:seconds(),end:seconds()+7*86400,copy:{en:{title:'',body:''}}});
export default function ContentDesk({data,selected,select,request,reload,expire,vaults}){
 const row=data.rows.find(r=>r.id===selected);
 const [doc,set]=useState(()=>row?.payload||blank()),[id,key]=useState(selected),[reason,note]=useState(''),[lang,language]=useState('en');
 const [extra,newLang]=useState(''),[error,fail]=useState(''),[busy,wait]=useState(false),[target,version]=useState(row?.revision||0);
 const [search,filter]=useState(''),[confirm,setConfirm]=useState('');
 const matches=data.rows.filter(r=>(r.id+' '+r.payload.copy.en.title).toLowerCase().includes(search.trim().toLowerCase()));
 const copy=doc.copy[lang]||{title:'',body:''},write=(k,v)=>set({...doc,[k]:v});
 const edit=(k,v)=>write('copy',{...doc.copy,[lang]:{...copy,[k]:v}});
 async function send(action){
   if(busy)return;wait(true);fail('');
   try{const r=await request('content',{id,action,reason,live:row?.live??null,revision:row?.revision||0,target,payload:doc});select(r.id);reload()}
   catch(e){if(e.status===401)expire();else fail(e.status===409?'The item changed or its schedule overlaps another release. Refresh to review the latest version.':e.status===422?'Check the schedule, build and translations. Courses need a valid layout and a winning route to publish.':e.message)}
   finally{wait(false)}
 }
 return <div className="content-desk studio"><section className="panel content-index"><div className="row"><div><h2>Content library</h2>{!data.rows.length&&<p>No content has been created yet.</p>}</div>{selected&&<button onClick={()=>select('')}>New item</button>}</div>
 {data.rows.length>0&&<><label>Find content<input type="search" value={search} onChange={e=>filter(e.target.value)} placeholder="Title or content ID"/></label>{matches.length?<div className="library-grid">{matches.map(r=><button className="library-item" key={r.id} aria-pressed={selected===r.id} onClick={()=>select(r.id)}><b>{r.payload.copy.en.title}</b><small>{r.id} · {r.live?'Published v'+r.live:'Draft'} · Edited v{r.revision}</small></button>)}</div>:<p>No matching content.</p>}</>}</section>
 <section className="panel"><h2>{selected?'Edit content':'Create content'}</h2><form className="desk-form studio-form" onSubmit={e=>{e.preventDefault();send('draft')}}>
 <fieldset className="wide desk-form"><legend>Delivery</legend>
 <label>Content ID<input value={id} disabled={!!selected} required pattern="[a-z](?:[a-z0-9]|-){2,39}" maxLength="40" onChange={e=>key(e.target.value)} placeholder="neon-junction-practice"/></label>
 <label>Type<select aria-label="Content type" value={doc.layout?.format===1?'course':doc.kind} onChange={e=>{
   const type=e.target.value,course=type==='course',outfit=type==='outfit',mission=type==='mission';
   set({...doc,kind:course?'practice':type,goal:doc.goal||'clear',days:doc.days||1,coins:doc.coins||40,
    platform:mission?'all':doc.platform,minBuild:mission?(doc.level>10?29:24):(course||outfit)?Math.max(26,doc.minBuild):doc.minBuild,
    layout:course?newCourse():undefined,proof:'',level:course?2:type==='news'||outfit?0:doc.level||1,
    ...(outfit?{suit:0,armor:0,visor:0,trail:0,projection:0,emote:0}:{})})
 }}><option value="news">Inbox announcement</option><option value="mission">Reward challenge</option><option value="hint">Vault hint</option><option value="practice">Featured practice</option><option value="course">New field course</option><option value="outfit">Featured courier</option></select></label>
 {doc.kind==='outfit'?<Outfit doc={doc} write={write}/>:doc.layout?.format===1?<Course layout={doc.layout} change={l=>write('layout',l)} request={request}/>:<>
 {doc.kind!=='news'&&<label>Vault<select value={doc.level} onChange={e=>set({...doc,level:+e.target.value,minBuild:doc.kind==='mission'?(+e.target.value>10?29:24):Math.max(doc.minBuild,+e.target.value>10?29:24),layout:+e.target.value<=10 && doc.layout?{edits:[]}:undefined,proof:''})}>{vaults.map((v,i)=><option key={v} value={i+1}>{v}</option>)}</select></label>}
 {doc.kind==='practice'&&<label className="wide"><input type="checkbox" checked={!!doc.layout} onChange={e=>set({...doc,layout:e.target.checked?(doc.level>10?{format:2,edits:[]}:{edits:[]}):undefined,proof:''})}/>Customize this layout</label>}
 {doc.kind==='practice'&&doc.layout&&doc.level>10&&<DistrictEditor key={doc.level} level={doc.level} layout={doc.layout} proof={doc.proof||''} request={request} change={(layout,proof)=>set(old=>({...old,layout,proof,minBuild:layout.acts?Math.max(36,old.minBuild):old.minBuild}))}/>}
 {doc.kind==='practice'&&doc.layout&&doc.level<=10&&<LayoutEditor level={doc.level} layout={doc.layout} proof={doc.proof||''} request={request} change={(layout,proof)=>set({...doc,layout,proof})}/>}
 </>}
 <label>Platform<select disabled={doc.kind==='mission'} value={doc.platform} onChange={e=>write('platform',e.target.value)}>{['all','ios','android','web','desktop'].map(v=><option key={v}>{v}</option>)}</select></label>
 {doc.kind==='mission'&&<><label>Achievement condition<select value={doc.goal} onChange={e=>write('goal',e.target.value)}><option value="clear">Clear the vault</option><option value="clean">Clear without a hit</option><option value="echo">Clear using Echo</option></select></label><label>Distinct UTC days<input type="number" min="1" max="31" required value={doc.days} onChange={e=>write('days',+e.target.value)}/></label><label>Event coins<input type="number" min="1" max="1000" required value={doc.coins} onChange={e=>write('coins',+e.target.value)}/></label></>}
 <label>Minimum build<input disabled={doc.kind==='mission'} type="number" value={doc.minBuild} min={doc.level>10?29:doc.layout?.format===1||doc.kind==="outfit"?26:24} max="999999" required onChange={e=>write('minBuild',+e.target.value)}/></label>
 {[['start','Starts (UTC)'],['end','Ends (UTC)']].map(([k,label])=><label key={k}>{label}<input type="datetime-local" value={Number.isFinite(doc[k])?toInput(doc[k]):''} required onChange={e=>write(k,fromInput(e.target.value))}/></label>)}
 </fieldset><fieldset className="wide desk-form"><legend>Player message</legend>
 <label>Language<select value={lang} onChange={e=>language(e.target.value)}>{Object.keys(doc.copy).map(l=><option key={l}>{l}</option>)}</select></label>
 <div className="translation"><label>Add translation<input value={extra} onChange={e=>newLang(e.target.value)} placeholder="e.g. fr-CA" maxLength="6"/></label><button type="button" disabled={!/^[a-z]{2,3}(-[A-Z]{2})?$/.test(extra)||!!doc.copy[extra]||Object.keys(doc.copy).length>=12} onClick={()=>{write('copy',{...doc.copy,[extra]:{title:'',body:''}});language(extra);newLang('')}}>Add language</button></div>
 <label className="wide">Title<input value={copy.title} onChange={e=>edit('title',e.target.value)} minLength="2" maxLength="52" required/></label>
 <label className="wide">Message<textarea value={copy.body} onChange={e=>edit('body',e.target.value)} minLength="3" maxLength="220" required rows="3"/></label>
 {(copy.title||copy.body||doc.kind==='practice')&&<div className="content-preview wide"><small>Mobile preview · {lang}</small><h3>{copy.title}</h3><p>{copy.body}</p>{doc.kind==='practice'&&<b>{doc.layout?.format===1?'Custom field course':'Practice '+vaults[doc.level-1]}</b>}</div>}</fieldset>
 <label className="wide">Change reason<input value={reason} required minLength="3" maxLength="140" onChange={e=>note(e.target.value)}/></label>
 <button className="primary" disabled={busy||doc.layout?.format===2&&!doc.layout.plan}>{busy?'Saving…':'Save draft'}</button></form>
 {row&&<div className="publish-actions"><label>Saved revision<select value={target} disabled={busy||!!confirm} onChange={e=>version(+e.target.value)}>{data.history.map(h=><option key={h.revision} value={h.revision}>v{h.revision} · {h.payload.copy.en.title}</option>)}</select></label>
 <p>Publishing serves the selected revision during its schedule. Pick an earlier saved revision to roll back.</p>
 <div className="quick-actions"><button disabled={busy||!!confirm||reason.trim().length<3||row.live===target} onClick={()=>setConfirm('publish')}>Publish revision</button>
 <button disabled={busy||!!confirm||reason.trim().length<3||row.live===null} onClick={()=>setConfirm('withdraw')}>Withdraw item</button></div>
 {confirm&&<div className="action-form" role="group" aria-label="Confirm publication change"><p>{confirm==='publish'?'Show '+id+' revision '+target+' to its scheduled audience?':'Withdraw '+id+' from the game? Its saved revisions remain available.'}</p>
 <div className="quick-actions"><button autoFocus disabled={busy} onClick={()=>setConfirm('')}>Go back</button><button disabled={busy||reason.trim().length<3} onClick={()=>{const action=confirm;setConfirm('');send(action)}}>{confirm==='publish'?'Confirm publication':'Confirm withdrawal'}</button></div></div>}</div>}
 {error&&<p role="alert">{error}</p>}</section>
 <section className="panel wide"><h2>Publishing history</h2>{data.changes.length?data.changes.map((c,i)=><div className="kv" key={i}><span>{c.channel} · v{c.revision} · {c.action}<small>{c.reason}</small></span><span>{c.editor}<small>{new Date(c.changed*1000).toISOString().slice(0,16).replace('T',' ')} UTC</small></span></div>):<p>No publishing activity yet.</p>}</section></div>;
}
