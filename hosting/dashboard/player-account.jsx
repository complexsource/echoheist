import React,{useState} from 'react';

const badges=['First extraction','Clean getaway','Chain reaction','Misdirection','Quick hands','Against the clock','Master thief','Perfect score','Twin signal','Collector','Full manifest','Silent route','Ghost story','Diversion','Against the odds','Grounded','Under par','No shortcuts','Overtime','Seven mornings','Relay crew','Last light','Master of disguise','Perfect ten'];
const modes=['Easy','Normal','Expert'];
function recordPeriod(record){
  if(record.kind==='campaign')return 'All time';
  const day=record.kind==='relay'?record.period*7-2:record.period;
  const date=new Date(Date.UTC(2025,0,1)+day*86400000).toISOString().slice(0,10);
  return record.kind==='relay'?'Week of '+date:date;
}
const actions={enroll:'Enable online test',revoke:'Revoke online test',edit:'Edit profile',suspend:'Suspend account',reactivate:'Reactivate account',delete:'Permanently delete'};
const reasons=['Player request','Profile correction','Policy violation','Review completed','Test account cleanup'];

export function AccountControls({data,manage,request,expire,refresh,removed,stamp}){
  const {player,account}=data;
  const [identity,showIdentity]=useState(null),[action,choose]=useState(''),[reason,setReason]=useState('');
  const [username,setUsername]=useState(''),[fullName,setName]=useState(''),[confirmId,confirm]=useState('');
  const [busy,wait]=useState(false),[error,fail]=useState(''),[message,notify]=useState('');
  const testing=action==='enroll'||action==='revoke';
  function begin(next){
    choose(next);setReason(['enroll','revoke'].includes(next)?'Closed playtest':'');confirm('');fail('');notify('');
    setUsername(player.name);setName(identity?.fullName||'');
  }
  async function reveal(){
    wait(true);fail('');
    try{showIdentity(await request('player-identity',{id:player.id}));}
    catch(e){if(e.status===401)expire();else fail(e.message);}
    finally{wait(false);}
  }
  async function save(e){
    e.preventDefault();if(busy)return;wait(true);fail('');
    try{
      await request('player-change',{id:player.id,action,reason,revision:account.revision,
        ...(action==='edit'?{username:username.trim(),...(identity?.fullName&&player.registered?{fullName:fullName.trim()}:{})}:{}),
        ...(testing?{confirmId:player.id,username:player.name}:{}),
        ...(action==='delete'?{confirmId}: {})});
      if(action==='delete'){removed();return;}
      if(action==='edit'&&identity?.fullName)showIdentity({...identity,fullName:fullName.trim()});
      choose('');notify(testing?(action==='enroll'?'Online test enabled. Reopen Crew in the game.':'Online test revoked.'):action==='edit'?'Profile updated.':action==='suspend'?'Account suspended. Existing sessions were closed.':'Account reactivated.');
      await refresh();
    }catch(e){
      if(e.status===401)expire();
      else if(e.status===422&&testing)fail('This test requires a registered profile with a saved age of 18 or above.');
      else if(e.status===409){showIdentity(null);choose('');fail('The username is in use or the account changed. Review the refreshed profile before trying again.');await refresh();}
      else fail(e.message);
    }finally{wait(false);}
  }
  return <section className="account-section"><h3>Account details</h3>
    <dl className="facts">{[['Player ID',player.id],['Game username',player.name],['Account type',account.accountType],
      ['Account status',account.suspended?'Suspended':'Active'],['Registered',stamp(player.created)],
      ['Last sign-in',account.authenticated?stamp(account.authenticated):'No recorded sign-in'],['Last active',stamp(player.lastSeen)],
      ['Daily check-ins',account.loginTotal],['Check-in streak',account.streak]]
      .map(([label,value])=><div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}</dl>
    {manage&&<>{identity?<><dl className="facts private-facts">{[['Full name',identity.fullName],['Registered email',identity.email],[identity.ageAtRegistration?'Age at registration':'Age',identity.ageCapped?'21+':identity.age]].map(([k,v])=><div key={k}><dt>{k}</dt><dd>{v??'Not recorded'}</dd></div>)}</dl>
      <button disabled={busy||!!action} onClick={()=>showIdentity(null)}>Hide private details</button></>:
      <button disabled={busy||!!action} onClick={reveal}>View private details</button>}
      {(!!account.testUntil || (!!player.registered && account.canEnroll))&&<div className="test-access">
        <h4>Closed online test</h4>
        <p>{account.testUntil?'Enabled until '+stamp(account.testUntil)+'.':'Invite this player for 14 days.'} India, United States, United Kingdom, Canada and Australia. Ages 18+.
          {account.accountType!=='Google'?' This player must link Google before joining.':''}</p>
        <button disabled={busy||!!action} onClick={()=>begin(account.testUntil?'revoke':'enroll')}>{actions[account.testUntil?'revoke':'enroll']}</button>
      </div>}
      <div className="account-actions">{['edit',account.suspended?'reactivate':'suspend','delete'].map(k=><button className={k==='delete'?'danger':''} key={k} disabled={busy||!!action} onClick={()=>begin(k)}>{actions[k]}</button>)}</div></>}
    {action&&<form className="action-form" onSubmit={save}><h4>{actions[action]}</h4>
      {action==='edit'&&<><label>Game username<input autoFocus required minLength="3" maxLength={player.registered?20:16} pattern={player.registered?'[A-Za-z][A-Za-z0-9_]{2,19}':undefined} value={username} onChange={e=>setUsername(e.target.value)}/></label>
        {!!player.registered&&(identity?identity.fullName&&<label>Full name<input required maxLength="80" value={fullName} onChange={e=>setName(e.target.value)}/></label>:<p>View private details first to edit a name already on file.</p>)}</>}
      {action==='suspend'&&<p>Current sessions will close. The player can sign in again after reactivation. Their progress and rewards are kept.</p>}
      {action==='reactivate'&&<p>The player can sign in again using their existing account.</p>}
      {action==='delete'&&<><p>This permanently removes this account’s private profile, sign-ins, cloud save, scores, coins, rewards, entries, social links and linked gameplay history. Staff audit and safety records retain anonymised entries. Offline copies on devices and existing backups follow their own lifecycle.</p>
        <label>Type the player ID to confirm<input autoFocus required autoComplete="off" spellCheck="false" value={confirmId} onChange={e=>confirm(e.target.value)}/></label></>}
      {testing?<p>{action==='enroll'?'Allow '+player.name+' to opt in to rankings, friends, challenges, races and tournaments after Google sign-in and region confirmation? Public access stays unchanged.':'End competition access on every device for '+player.name+'? Their private save and account will remain available.'}</p>:<label>Reason for account action<select required value={reason} onChange={e=>setReason(e.target.value)}><option value="">Select a reason</option>{reasons.map(r=><option key={r}>{r}</option>)}</select></label>}
      <div className="quick-actions"><button type="button" disabled={busy} onClick={()=>begin('')}>Cancel</button><button className={action==='delete'?'danger-solid':'primary'} disabled={busy||!reason||(action==='delete'&&confirmId!==player.id)}>{busy?'Saving…':action==='edit'?'Save profile':'Confirm '+actions[action].toLowerCase()}</button></div>
    </form>}
    {error&&<p role="alert">{error}</p>}{message&&<p role="status">{message}</p>}
  </section>;
}

export function PlayerProgress({data,Table,stamp}){
  const {progress,records,events,wallet,timedRecords,missions}=data;
  const awards=progress?badges.filter((_,i)=>(progress.medals&(1<<i))!==0):[];
  const titles=wallet.items.filter(t=>t.owned).map(t=>t.title);
  return <section className="account-section"><h3>Campaign and rewards</h3>
    {progress?<><dl className="facts">{[['Vaults unlocked',progress.unlocked],['Total clears',progress.clears],['Clean clears',progress.clean],['Stars',progress.stars.reduce((a,b)=>a+b,0)],['Daily clears',progress.dailyClears],['Campaign credits',progress.credits]].map(([k,v])=><div key={k}><dt>{k}</dt><dd>{v??0}</dd></div>)}</dl>
      <p>Completed vaults · {progress.stars.map((stars,i)=>stars>0?String(i+1):null).filter(Boolean).join(', ')||'None recorded'}</p>
      <p>Achievements · {awards.join(', ')||'None earned'}</p></>:<p>No cloud campaign save yet.</p>}
    <p>Owned callsigns · {titles.join(', ')||'None earned'}</p>
    <h3>Verified campaign records</h3><Table titles={['Vault','Difficulty','Score','Time','Board rank']}>{records.map(r=><tr key={r.level+'-'+r.mode}><td>{r.level}</td><td>{modes[r.mode]}</td><td>{r.points}</td><td>{(r.ms/1000).toFixed(3)} s</td><td>{r.position?'#'+r.position:'Unlisted'}</td></tr>)}</Table>
    <h3>Recent tournaments</h3><Table titles={['Event','Joined','Status','Score','Place']}>{events.map(e=><tr key={e.id}><td>{e.title}</td><td>{stamp(e.joined)}</td><td>{e.excluded?'Excluded':e.status}</td><td>{e.points??'—'}</td><td>{e.place??'—'}</td></tr>)}</Table>
    <details><summary>Daily, relay and fastest records ({timedRecords.length})</summary><Table titles={['Activity','Period','Vault','Difficulty','Score','Time']}>{timedRecords.map(r=><tr key={[r.kind,r.period,r.level,r.mode,r.fast].join('-')}><td>{r.kind}{r.fast?' · fastest':''}</td><td>{recordPeriod(r)}</td><td>{r.level}</td><td>{modes[r.mode]}</td><td>{r.points}</td><td>{(r.ms/1000).toFixed(3)} s</td></tr>)}</Table></details>
    <details><summary>Challenge participation ({missions.length})</summary><Table titles={['Challenge','Qualifying days','Last played (UTC)']}>{missions.map(m=><tr key={m.channel}><td>{m.channel}</td><td>{m.days}</td><td>{new Date(m.lastDay*86400000).toISOString().slice(0,10)}</td></tr>)}</Table></details>
  </section>;
}
