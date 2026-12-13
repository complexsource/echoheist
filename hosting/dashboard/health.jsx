import React,{useState} from 'react';

export function Health({data,Table}){
 return <div className="report-body"><div className="grid"><section className="panel"><h2>Current alerts</h2>
 {data.alerts.length?data.alerts.map(a=><p key={a.area}><strong>{a.area}</strong> · {a.reason}</p>):<p>No alert thresholds crossed in the last hour.</p>}</section>
 <section className="panel"><h2>Traffic window</h2><p>{new Date(data.since*1000).toLocaleTimeString()} – {new Date(data.at*1000).toLocaleTimeString()}</p>
 <small>Server errors and requests taking at least one second are counted independently.</small></section></div>
 <section className="panel"><h2>Live friend races</h2>
 <p><strong>{data.duels.rooms-data.duels.waiting-data.duels.finished}</strong> racing · <strong>{data.duels.waiting}</strong> waiting for a friend · <strong>{data.duels.finished}</strong> showing results</p>
 <small>Open rooms at the last refresh. An invitation expires after 45 seconds. An Arena race lasts up to four minutes. Older clients can race for five minutes.</small></section>
 <section className="panel"><h2>Service response times</h2><Table titles={['Service','Requests','Server errors','Rejected','Over 1s','Average','Peak']}>{data.rows.map(r=><tr key={r.area}><td>{r.area}</td><td>{r.requests}</td><td>{r.errors}</td><td>{r.rejected}</td><td>{r.slow}</td><td>{r.mean} ms</td><td>{r.peak} ms</td></tr>)}</Table></section>
 <section className="panel"><h2>Game reliability · last 24 hours</h2>
 <p>Optional gameplay reports. Interrupted sessions ended without a normal pause or exit. Closing a tab or losing power can cause this too.</p>
 {data.faults?.length?<Table titles={['Platform','Build','Reporting devices','Exceptions','Interruptions','Last seen']}>{data.faults.map(f=><tr key={f.platform+f.build}><td>{f.platform}</td><td>{f.build}</td><td>{f.devices}</td><td>{f.exceptions}</td><td>{f.interrupted}</td><td>{new Date(f.recent*1000).toLocaleString()}</td></tr>)}</Table>:<small>No client error reports in this window.</small>}</section></div>;
}
export function SupportAccess({id,history,request,expire,allow}){
 const [reason,note]=useState(''),[expanded,open]=useState(false),[busy,wait]=useState(false),[feedback,tell]=useState(''),[rows,update]=useState(history);
 async function lock(e){
   e.preventDefault();wait(true);
   try{await request('lock-sessions',{id,reason});const r=await request('player?id='+id);update(r.support);tell('Sessions closed. The player can sign in again with their linked provider.');open(false);note('')}
   catch(e){if(e.status===401)expire();else tell(e.message)}finally{wait(false)}
 }
 return <section><h3>Account access</h3>{rows.map((r,i)=><p key={i}>{new Date(r.occurred*1000).toLocaleDateString()} · {r.actor} · {r.reason}</p>)}
 {allow&&(expanded?<form className="desk-form" onSubmit={lock}><p className="wide">This signs the player out on every device and expires unused recovery codes. Their linked sign-in can recover the profile.</p>
 <label>Support reason<input value={reason} onChange={e=>note(e.target.value)} minLength="8" maxLength="140" required/></label><div className="quick-actions"><button type="button" onClick={()=>open(false)}>Cancel</button><button disabled={busy}>Confirm sign-out</button></div></form>:<button onClick={()=>open(true)}>Close player sessions</button>)}
 {feedback&&<p role="status">{feedback}</p>}</section>;
}
