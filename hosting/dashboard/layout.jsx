import React,{useEffect,useState} from 'react';

export function VaultDiagram({map,run,frame=0,activity}){
 const top=Math.min(...map.decks.map(d=>d.y))-60,bottom=Math.max(...map.decks.map(d=>d.y))+60;
 const dot=run?.positions?.[frame];
 return <svg className="vault-plan" viewBox={'-20 '+top+' 1712 '+(bottom-top)} role="img" aria-label="Vault platforms, ladders, hazards, crystals and replay path">
 {map.decks.map((d,i)=><line key={'d'+i} x1={d.left} x2={d.right} y1={d.y} y2={d.y} stroke={activity?activity.color(i):'#91b6d6'} strokeWidth={activity?.selected===i?23:12}><title>{activity?activity.label(i):'Deck '+(i+1)}</title></line>)}
 {map.ladders.map((l,i)=><line key={'l'+i} x1={l.x} x2={l.x} y1={map.decks[l.top].y} y2={map.decks[l.bottom].y} stroke="#efb953" strokeWidth="10" strokeDasharray="7 3"/>)}
 {map.crystals.map((g,i)=><circle key={'g'+i} cx={g.x} cy={map.decks[g.deck].y-18} r="12" fill="#ffd568"/>)}
 {map.hazards.map((g,i)=><circle key={'h'+i} cx={g.x} cy={map.decks[g.deck].y-14} r="14" fill="#f07479"/>)}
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
