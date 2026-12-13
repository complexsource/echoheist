import React,{useState} from 'react';

export function Economy({data,request,reload,expire}){
 const [reason,note]=useState(''),[error,fail]=useState(''),[busy,wait]=useState(false),[sku,choose]=useState('');
 const item=data.items.find(i=>i.sku===sku);
 async function save(e,action){
   e.preventDefault();if(busy)return;const form=new FormData(e.currentTarget);wait(true);fail('');
   try{
     const body=action==='rules'?{revision:data.rules.revision,first:+form.get('first'),clean:+form.get('clean')}:
       {sku:sku||form.get('sku'),title:form.get('title'),price:+form.get('price'),active:form.has('active'),revision:item?.revision||0};
     await request('economy',{...body,action,reason});if(action==='item')choose(body.sku);note('');reload();
   }catch(e){if(e.status===401)expire();else fail(e.message)}finally{wait(false)}
 }
 return <><section className="panel report-controls"><label>Change reason<input value={reason} onChange={e=>note(e.target.value)} maxLength="140" placeholder="Describe the balance change"/></label>{error&&<p role="alert">{error}</p>}</section>
 <div className="grid"><section className="panel"><h2>Achievement rewards</h2><p>Event coins awarded once per vault after server replay verification.</p>
 <form className="desk-form" key={data.rules.revision} onSubmit={e=>save(e,'rules')}>{[['first','First clear',data.rules.first_clear],['clean','First clean clear',data.rules.clean_clear]].map(([k,title,v])=><label key={k}>{title}<input name={k} type="number" required min="0" max="1000" defaultValue={v}/></label>)}<button disabled={busy||reason.trim().length<3}>Save awards</button></form></section>
 <section className="panel"><h2>Callsign shop</h2><label>Reward<select value={sku} onChange={e=>choose(e.target.value)}><option value="">New callsign</option>{data.items.map(i=><option key={i.sku} value={i.sku}>{i.title}</option>)}</select></label>
 <form className="desk-form" key={sku+'-'+(item?.revision||0)} onSubmit={e=>save(e,'item')}>
 {!sku&&<label>Reward ID<input name="sku" required maxLength="32" placeholder="e.g. skyline-ace"/></label>}
 <label>Callsign<input name="title" required minLength="2" maxLength="32" defaultValue={item?.title||''}/></label>
 <label>Event coins<input name="price" type="number" required min="1" max="10000" defaultValue={item?.price||40}/></label>
 <label><input type="checkbox" name="active" defaultChecked={item?!!item.active:true}/>Available to redeem</label>
 <button disabled={busy||reason.trim().length<3}>Save callsign</button></form></section>
 <section className="panel"><h2>Coin movement</h2><small>Last 30 days</small>{data.flow.length?data.flow.map(f=><div className="kv" key={f.source}>{f.source} · {f.entries} entries<b>{f.coins} coins</b></div>):<p>No coins recorded in this period.</p>}</section>
 <section className="panel"><h2>Challenge participation</h2>{data.missions.length?data.missions.map(m=><div className="kv" key={m.channel}>{m.channel}<b>{m.players} players · {m.qualifying_days} qualifying days</b></div>):<p>No recorded challenge days yet.</p>}</section>
 <section className="panel"><h2>Reward changes</h2>{data.log.length?data.log.map((r,i)=><div className="kv" key={i}><span>{r.subject} · {r.detail}</span><b>{r.actor}</b></div>):<p>No reward settings have changed.</p>}</section></div></>;
}

export function SupportCoins({wallet,id,request,allow,expire}){
 const [data,show]=useState(wallet),[reason,note]=useState(''),[amount,value]=useState(''),[receipt,choose]=useState(''),[error,fail]=useState(''),[busy,wait]=useState(false);
 const [operation,identify]=useState(()=>crypto.randomUUID().replaceAll('-',''));
 const change=f=>v=>{f(v);identify(crypto.randomUUID().replaceAll('-',''))};
 async function submit(e){
   e.preventDefault();if(busy)return;wait(true);fail('');
   try{show(await request('adjust-wallet',{id,reason,requestId:operation,...(receipt?{reverse:+receipt}:{amount:+amount})}));note('');value('');choose('');identify(crypto.randomUUID().replaceAll('-',''))}
   catch(e){if(e.status===401)expire();else fail(e.status===409?'The balance or receipt cannot support this adjustment.':e.message)}finally{wait(false)}
 }
 return <section><h3>Event coins · {data.balance}</h3>{data.receipts.map(r=><div className="kv" key={r.seq}>#{r.seq} · {r.source}<b>{r.amount}</b></div>)}
 {allow&&<form className="desk-form" onSubmit={submit}><label>Action<select value={receipt} onChange={e=>change(choose)(e.target.value)}><option value="">Award coins</option>{data.receipts.filter(r=>r.source==='support-credit').map(r=><option key={r.seq} value={r.seq}>Reverse receipt #{r.seq}</option>)}</select></label>
 {!receipt&&<label>Coins<input type="number" min="1" max="10000" required value={amount} onChange={e=>change(value)(e.target.value)}/></label>}
 <label>Reason<input required minLength="3" maxLength="140" value={reason} onChange={e=>change(note)(e.target.value)}/></label>
 <button disabled={busy}>Apply adjustment</button>{error&&<p role="alert">{error}</p>}</form>}</section>;
}
