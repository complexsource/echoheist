import React,{useState} from 'react';
import {Replay} from './layout.jsx';

const deck=i=>({left:i?126:0,right:i?1546:1672,ladder:i?(i%2?1290:310):0,crystal:i%2?620:950,hazard:0,guard:0,surface:0});
export const newCourse=()=>({format:1,theme:1,start:210,gate:1340,dashMs:1100,echoMs:5000,edits:[],rows:[deck(0),deck(1),deck(2)]});
function Numeric({label,value,set,min=0,max=1672}){
 return <label>{label}<input type="number" required value={value??''} min={min} max={max} onChange={e=>set(e.target.value===''?null:e.target.valueAsNumber)}/></label>;
}
export function Course({layout,change,request}){
 const [at,pick]=useState(0),[proof,verify]=useState(null),[busy,wait]=useState(false),[error,fail]=useState('');
 const {rows}=layout,index=Math.min(at,rows.length-1),row=rows[index];
 function update(k,v){verify(null);fail('');change({...layout,[k]:v})}
 function set(k,v){update('rows',rows.map((d,i)=>index===i?{...d,[k]:v}:d))}
 async function preview(){
   wait(true);fail('');verify(null);
   try{const r=await request('layout',{level:2,layout,trace:true});
     if(!r.run)fail('The route runner could not escape. Check the ladder connections, hazards and patrols before publishing.');
     else verify({layout,r});
   }catch(e){fail(e.status===422?'Check deck widths, ladder support, spawn safety and item positions.':e.message)}
   finally{wait(false)}
 }
 return <fieldset className="wide course"><legend>New field course</legend>
 <p>Build from the street up. Collect one crystal per deck, pass the gate and climb to extraction. These rules apply only to this course.</p>
 <div className="desk-form"><label>District<select value={layout.theme} onChange={e=>update('theme',+e.target.value)}><option value={1}>Junction</option><option value={3}>Frost</option><option value={4}>Orbital</option></select></label>
 {[['start','Street start',75,1597],['gate','Top gate',48,1624],['dashMs','Dash recharge (ms)',600,3500],['echoMs','Echo recharge (ms)',3600,9000]].map(([k,label,min,max])=><Numeric key={k} {...{label,min,max}} value={layout[k]} set={v=>update(k,v)}/>)}</div>
 <svg className="course-view" role="img" aria-label="Live course plan, bottom to top" viewBox={'-22 -82 1716 '+(rows.length*168)}>
 {rows.map((d,i)=><g key={i} transform={'translate(0 '+((rows.length-i-1)*168)+')'}>
  {i>0&&<path d={'M'+d.ladder+' 0v168'} stroke="#ffbe53" strokeWidth="26" strokeDasharray="8 7"/>}
  <rect x={d.left} y="0" width={Math.max(0,d.right-d.left)} height="18" rx="6" fill={i===index?'#5eead4':'#627da1'}/>
  <path d={'M'+d.crystal+' -70l22 30 -22 30 -22 -30z'} fill="#ffca62"/>
  {!!d.guard&&<rect x={d.guard-21} y="-51" width="42" height="42" rx="12" fill="#f475bc"/>}
  {!!d.hazard&&<path d={'M'+d.hazard+' -56l24 50h-48z'} fill="#ff785e"/>}
  {i===0&&<circle cx={layout.start} cy="-31" r="22" fill="white"/>}
  {i===rows.length-1&&<rect x={layout.gate-32} y="-69" width="64" height="64" fill="none" stroke="#6ee7ef" strokeWidth="12"/>}
 </g>)}</svg>
 <div className="quick-actions">{rows.map((_,i)=><button key={i} type="button" aria-pressed={i===index} onClick={()=>pick(i)}>Deck {i+1}</button>)}
 <button type="button" disabled={rows.length>=5} onClick={()=>{update('rows',[...rows,deck(rows.length)]);pick(rows.length)}}>Add deck</button>
 <button type="button" disabled={rows.length<=2} onClick={()=>{update('rows',rows.slice(0,-1));pick(rows.length-2)}}>Remove top deck</button></div>
 <p>Positions run from 0 to 1672. Leave 48 units at edges and 32 on the deck below each ladder. Set a guard or hazard to zero to remove it.</p>
 <div className="desk-form">{Object.entries({left:'Left edge',right:'Right edge',ladder:'Ladder from below',crystal:'Crystal',hazard:'Arc hazard',guard:'Patrol start'}).map(([k,label],i)=>index===0&&i<3?null:<Numeric key={k} label={label} value={row[k]} set={v=>set(k,v)}/>)}
 <label>Surface<select value={row.surface} onChange={e=>set('surface',+e.target.value)}>{['Steel','Ice','Left conveyor','Right conveyor'].map((v,i)=><option key={v} value={i}>{v}</option>)}</select></label></div>
 <button type="button" onClick={preview} disabled={busy}>{busy?'Checking the path…':'Verify new course'}</button>
 {error&&<p role="alert">{error}</p>}{proof?.layout===layout&&<Replay evidence={proof.r}/>}</fieldset>
}
const palette={suit:['Tangerine','Polar','Orchid','Solar','Twilight','Mint','Rose','Seafoam','Iris','Apricot','Sky','Lime'],armor:['Porcelain','Carbon','Lagoon','Honey','Opal','Plum','Deep blue','Spruce','Berry','Frost','Forest'],visor:['Cyan','Acid','Flare','Bloom','Dawn'],trail:['Glacier','Sunset','Aurora','Cherry','Comet'],projection:['Violet','Fuchsia','Iris','Jade','Solar'],emote:['Salute','Wave','Spotlight','Nova']};
export function Outfit({doc,write}){
 return <fieldset className="wide desk-form"><legend>Featured courier</legend>
 <p className="wide">Players equip this temporary look from the inbox. Their previous locker choices return after expiry.</p>
 {Object.entries(palette).map(([k,items],i)=><label key={k}>{['Scarf','Armor','Visor','Dash trail','Echo color','Victory animation'][i]}<select value={doc[k]} onChange={e=>write(k,+e.target.value)}>{items.map((label,j)=><option key={label} value={j}>{label}</option>)}</select></label>)}</fieldset>
}
