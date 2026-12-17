import React,{useEffect,useState} from 'react';

export function VaultDiagram({map,run,frame=0,activity}){
 const top=Math.min(...map.decks.map(d=>d.y),...(map.rooms||[]).flatMap(c=>[c.y,c.altitude]))-60,bottom=Math.max(...map.decks.map(d=>d.y))+60;
 const dot=run?.positions?.[frame];
 return <svg className="vault-plan" viewBox={'-20 '+top+' 1712 '+(bottom-top)} role="img" aria-label="Vault platforms, ladders, hazards, crystals and replay path">
 {map.decks.map((d,i)=><line key={'d'+i} x1={d.left} x2={d.right} y1={d.y} y2={d.y} stroke={activity?activity.color(i):'#91b6d6'} strokeWidth={activity?.selected===i?23:12}><title>{activity?activity.label(i):'Deck '+(i+1)}</title></line>)}
 {map.ladders.map((l,i)=><line key={'l'+i} x1={l.x} x2={l.x} y1={map.decks[l.top].y} y2={map.decks[l.bottom].y} stroke="#efb953" strokeWidth="10" strokeDasharray="7 3"/>)}
 {map.crystals.map((g,i)=><circle key={'g'+i} cx={g.x} cy={map.decks[g.deck].y-18} r="12" fill="#ffd568"/>)}
 {map.hazards.map((g,i)=><circle key={'h'+i} cx={g.x} cy={map.decks[g.deck].y-14} r="14" fill="#f07479"/>)}
 {map.rooms?.map((c,i)=><g key={'r'+i}>
  {c.pulse&&<circle cx={c.x} cy={c.y} r="22" fill="#ff837b"><title>Hazard · crossing {i+1}</title></circle>}
  {c.beast&&<circle cx={c.spawn} cy={c.altitude} r="22" fill="#c5a0ff"><title>Enemy spawn · crossing {i+1}</title></circle>}
 </g>)}
 {run&&<polyline fill="none" stroke="#756ace" strokeWidth="6" points={run.positions.map(p=>p[1]+','+(p[2]-14)).join(' ')}/>}
 {dot&&<circle cx={dot[1]} cy={dot[2]-14} r="19" fill="#59f2dd"/>}</svg>;
}
export function Replay({evidence}){
 const [f,seek]=useState(0),{map,run}=evidence;
 return <><VaultDiagram map={map} run={run} frame={Math.min(f,run.positions.length-1)}/>
 <label>Replay time · {(run.positions[Math.min(f,run.positions.length-1)][0]/60).toFixed(1)}s<input type="range" value={Math.min(f,run.positions.length-1)} min="0" max={run.positions.length-1} onChange={e=>seek(+e.target.value)}/></label>
 <p>{run.points.toLocaleString()} verified points · {(run.ms/1000).toFixed(3)}s · rules v{evidence.version}</p></>;
}
export function LayoutEditor({level,layout,proof,change,request}){
 const [kind,type]=useState('crystal'),[index,select]=useState(0),[x,move]=useState(''),[evidence,show]=useState(null),[error,fail]=useState(''),[busy,wait]=useState(false);
 const [signature,stamp]=useState('');const current=JSON.stringify([level,layout,proof]);
 useEffect(()=>{let active=true;request('layout',{level,layout:{edits:[]}}).then(r=>{if(active){show(r);stamp('');type('crystal');select(0);move('');fail('')}}).catch(e=>{if(active)fail(e.message)});return ()=>{active=false}},[level,request]);
 async function validate(){wait(true);fail('');try{const r=await request('layout',{level,layout,proof,trace:true});show(r);stamp(current);if(!r.run)fail('This route did not reach the exit. Adjust the layout or supply a winning replay.')}
 catch(e){fail(e.status===422?'An object is outside its supported deck. Check the edits.':e.message)}finally{wait(false)}}
 const map=evidence?.map;
 const objects=map?(kind==='crystal'?map.crystals:kind==='ladder'?map.ladders:kind==='hazard'?map.hazards:map.decks):[];
 const at=objects[index]?.[kind==='left'||kind==='right'?kind:'x'];
 return <fieldset className="layout-editor wide"><legend>Vault layout</legend>
 {map&&(evidence.run&&signature===current?<Replay evidence={evidence}/>:<VaultDiagram map={map}/>)}
 <div className="desk-form"><label>Element<select value={kind} onChange={e=>{type(e.target.value);select(0);move('')}}>{['crystal','ladder','hazard','left','right'].map(k=><option value={k} key={k}>{k==='left'?'Platform left edge':k==='right'?'Platform right edge':k}</option>)}</select></label>
 <label>Element number<select value={index} onChange={e=>{select(+e.target.value);move('')}}>{objects.map((_,i)=><option key={i} value={i}>{i+1}</option>)}</select></label>
 <label>Horizontal position<input type="number" value={x} min="0" max="1672" placeholder={String(at??'')} onChange={e=>move(e.target.value)}/></label>
 <button type="button" disabled={busy||at===undefined||x===''||!Number.isInteger(+x)||+x<0||+x>1672} onClick={()=>change({edits:[...layout.edits.filter(e=>e.kind!==kind||e.index!==index),{kind,index,x:+x}]},proof)}>Set position</button></div>
 {layout.edits.map(e=><div className="kv" key={e.kind+e.index}>{e.kind} {e.index+1} · x {e.x}<button type="button" onClick={()=>change({edits:layout.edits.filter(v=>v!==e)},proof)}>Remove edit</button></div>)}
 <details><summary>Winning replay</summary><label>Use the built-in route or paste a recorded input tape<textarea value={proof} maxLength="12000" onChange={e=>change(layout,e.target.value.trim())}/></label></details>
 <button type="button" disabled={busy} onClick={validate}>{busy?'Replaying…':'Verify route and preview'}</button>{error&&<p role="alert">{error}</p>}</fieldset>;
}

import {chapters} from '../catalogue.mjs';
const risks=['Clear','Scan','Sweep','Rush','Beam','Crush'];
const powers=['','Slipstream','Petal leap','Guard shell','Light veil','Time lens','Gravity pin','Echo anchor','Current burst','Frost core'];
const districts=[
 ['Tideglass Bay','Jellyfish','Manta',['Reef','Pillars','Ridge','Twin bells','Descent','Trench','Bubbles','Undertow','Mirrors','Deep locks']],
 ['Ember Works','Press','Beetle',['Belt','Open belt','Casting bed','Hoist','Return line','Furnace','Magnet','Counterweight','Cooling wheel','Final hoist']],
 ['Sky Gardens','Thorns','Owl',['Bloom','Updraft','Swing','Petals','Canopy','Lanterns','Headwind','Orchard','High vine','Temple']],
 ['Starfall Keep','Pendulum','Reflection',['Bridge','Moon dial','Rail','Upper span','Orbit','Inversion','Twin spans','Clock face','Spire','Seal']]
];
function encoded(rooms){
 const mask=key=>rooms.reduce((n,c,i)=>c[key]?n|(1<<i):n,0);
 return {format:2,edits:[],plan:rooms.map(c=>String.fromCharCode((c.reverse?65:97)+c.form)).join(''),
   pulses:mask('pulse'),patrols:mask('beast'),
   ...(rooms[0].act?{acts:rooms.map(c=>c.act),risks:rooms.map(c=>c.risk),tools:rooms.map(c=>c.tool)}:{})};
}
export function DistrictEditor({level,layout,change,request,proof}){
 const chapter=chapters[level-1];
 const [district,hazard,enemy,forms]=districts.find(d=>d[0]===chapter.district);
 const objectives=chapters.filter(c=>c.district===district).flatMap(c=>c.rooms.map((b,j)=>({id:c.id*100+j+1,title:c.id+' · '+b.name+' / '+b.task})));
 function passage(i){
   const at=i%chapter.rooms.length,b=chapter.rooms[at];
   return {act:level*100+at+1,risk:risks.indexOf(b.risk),tool:powers.indexOf(b.power)};
 }
 const [busy,wait]=useState(false),[error,fail]=useState(''),[evidence,show]=useState(null),[retry,again]=useState(0);
 const ready=!!layout.plan;
 // Read the actual campaign rooms once. Each draft remains independent of later campaign changes.
 useEffect(()=>{
   if(ready)return;
   let active=true;
   fail('');
   request('layout',{level}).then(data=>{
     if(active){change(encoded(data.map.rooms),'');show(data)}
   }).catch(e=>{if(active)fail(e.message)});
   return ()=>{active=false};
 },[level,ready,request,retry]);
 if(!ready)return <div className="wide" role="status">{error?<>{error} <button type="button" onClick={()=>again(retry+1)}>Reload crossings</button></>:'Loading crossings…'}</div>;
 const rooms=Array.from(layout.plan,(code,i)=>({form:code.toLowerCase().charCodeAt(0)-97,
   act:layout.acts?.[i],risk:layout.risks?.[i],tool:layout.tools?.[i],
   reverse:code===code.toUpperCase(),pulse:!!(layout.pulses&(1<<i)),beast:!!(layout.patrols&(1<<i))}));
 function update(next,tape=''){show(null);fail('');change(encoded(next),tape)}
 function edit(i,key,value){update(rooms.map((room,j)=>i===j?{...room,[key]:value}:room))}
 function move(i,j){const next=rooms.slice();next.splice(j,0,...next.splice(i,1));update(next)}
 async function verify(){
   wait(true);fail('');show(null);
   try{
     const result=await request('layout',{level,layout,proof,trace:true});
     show(result);
     if(!result.run)fail('No verified escape. Adjust the crossing order, hazards or enemies, or provide a winning replay before publishing.');
   }catch(e){fail(e.status===422?'Check the crossings and try again.':e.message)}
   finally{wait(false)}
 }
 return <fieldset className="layout-editor wide" disabled={busy}>
  <legend>{district} · {rooms.length} / 7 crossings</legend>
  <p>Build a practice route or tournament course. The campaign stays unchanged. Each crossing adds three crystals and a checkpoint.</p>
  <label><input type="checkbox" checked={!!layout.acts} onChange={e=>update(rooms.map((c,i)=>({...c,...(e.target.checked?passage(i):{act:0})})))}/>Add challenge passages</label>
  {layout.acts&&<p>Build 36 or newer. Choose a puzzle, threat and collectible for each crossing. Verify that the combination can be cleared.</p>}
  {rooms.map((room,i)=><div key={i} className="crossing">
    <label>Crossing {i+1}<select value={room.form} onChange={e=>edit(i,'form',+e.target.value)}>
      {forms.map((label,j)=><option key={j} value={j}>{String.fromCharCode(65+j)} · {label}</option>)}
    </select></label>
    <div className="row">{[['reverse','Right to left'],['pulse',hazard],['beast',enemy]].map(([key,label])=>
      <label key={key}><input type="checkbox" aria-label={label+' on crossing '+(i+1)} checked={room[key]} onChange={e=>edit(i,key,e.target.checked)}/>{label}</label>)}</div>
    {room.act&&<div style={{gridColumn:'1 / -1',display:'grid',gridTemplateColumns:'repeat(auto-fit,minmax(min(170px,100%),1fr))',gap:12}}>
     <label>Objective {i+1}<select value={room.act} onChange={e=>edit(i,'act',+e.target.value)}>{objectives.map(b=><option key={b.id} value={b.id}>{b.title}</option>)}</select></label>
     <label>Threat {i+1}<select value={room.risk} onChange={e=>edit(i,'risk',+e.target.value)}>{risks.map((v,j)=><option key={j} value={j}>{v}</option>)}</select></label>
     <label>Power {i+1}<select value={room.tool} onChange={e=>edit(i,'tool',+e.target.value)}>{powers.map((v,j)=>j>0&&<option key={j} value={j}>{v}</option>)}</select></label>
    </div>}
    <div className="row">
     <button type="button" disabled={i===0} onClick={()=>move(i,i-1)}>Move up</button>
     <button type="button" disabled={i===rooms.length-1} onClick={()=>move(i,i+1)}>Move down</button>
     <button type="button" disabled={rooms.length===1} onClick={()=>update(rooms.filter((_,j)=>i!==j))}>Remove</button>
    </div>
  </div>)}
  <button type="button" disabled={rooms.length>=7} onClick={()=>update([...rooms,{form:0,reverse:!rooms.at(-1).reverse,...(layout.acts?passage(rooms.length):{})}])}>Add crossing</button>
  <details><summary>Optional winning replay</summary><label>Recorded input tape<textarea value={proof} maxLength="12000" onChange={e=>update(rooms,e.target.value.trim())}/></label></details>
  <button type="button" className="primary" onClick={verify}>{busy?'Checking escape…':'Verify route and preview'}</button>
  {error&&<p role="alert">{error}</p>}
  {evidence&&<><small>Gold · crystals / Coral · hazards / Violet · enemy starts</small>
   {evidence.run?<Replay evidence={evidence}/>:<VaultDiagram map={evidence.map}/>}</>}
 </fieldset>;
}
