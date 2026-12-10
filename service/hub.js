'use strict';
(()=>{
  const base='/api/';
  const key='echo.local.key';
  if(!localStorage.getItem(key)){
    const bytes=crypto.getRandomValues(new Uint8Array(32));
    localStorage.setItem(key,Array.from(bytes,b=>b.toString(16).padStart(2,'0')).join(''));
  }
  async function api(path,method='GET',payload){
    const result=await fetch(base+path,{method,headers:{'Content-Type':'application/json',Authorization:'Bearer '+localStorage.getItem(key)},body:JSON.stringify(payload)});
    if(!result.ok)throw Error('Local request failed ('+result.status+')');
    if(result.status!==204)return result.json();
  }
  let note='';
  window.echoHub=async (op,content)=>{
    if(op===1){
      const [level,mode,kind,day,leg,tape]=content.split('|');
      try{
        const s=await api('race','POST',{level:+level,mode:+mode,kind,day:+day,leg:+leg,tape});
        note='Verified finish · '+s.points+' pts';
      }catch{note='This run could not be verified.';}
      return;
    }
    const profile=JSON.parse(content);
    const el=document.createElement('dialog');
    el.style='width:min(96vw,760px);max-height:94vh;overflow:auto;color:#eef7ff;background:#081633;border:2px solid #395378;border-radius:22px;padding:18px;font-size:16px;touch-action:pan-y';
    el.innerHTML=`<style>
      dialog *{touch-action:pan-y}dialog::backdrop{background:#030a18d9}
      dialog :is(input,button,select){border-radius:9px;font:16px Body;margin:4px;padding:10px 14px;border:none}
      dialog input{user-select:text;-webkit-user-select:text;width:195px}
      dialog output{color:#76ffdf;margin:12px 0;display:block}
      dialog article{border-bottom:1px solid #395378;display:flex;align-items:center;justify-content:space-between;gap:10px}
    </style><button style="float:right" id="closeHub">Close</button><strong>LOCAL HUB</strong> · <b></b>
      <output></output><select id="kind"><option>campaign</option><option>daily</option><option value="weekly">Weekly total</option><option value="relay">Relay leg</option></select>
      <select id="sort"><option value="points">High score</option><option value="time">Fastest</option></select>
      <select id="vault"></select><select id="mode"><option>Relaxed</option><option>Normal</option><option>Expert</option></select>
      <input maxlength="16" placeholder="Friend ID (optional)"><button id="find">Find runs</button><main style="isolation:auto;container-type:normal"></main>
      <button id="backup">Back up profile</button><button id="restore">Restore profile</button>`;
    document.body.appendChild(el);el.showModal();
    const $=s=>el.querySelector(s), message=s=>$('output').textContent=s;
    const close=()=>{el.close();el.remove();document.getElementById('game').focus();};
    el.oncancel=close;$('#closeHub').onclick=close;
    for(let i=1;i<=10;i++)$('#vault').add(new Option('Vault '+i,i));
    $('#mode').selectedIndex=profile.Mode;
    async function list(){
      const kind=$('#kind').value,level=+$('#vault').value,mode=$('#mode').selectedIndex;
      const sort=$('#sort').value;
      const friend=$('input').value.trim().toUpperCase();
      const result=await api('board?'+new URLSearchParams({kind,level,mode,friend,sort}));
      $('main').replaceChildren();
      for(const [i,row] of result.entries()){
        const entry=document.createElement('article');
        entry.textContent=(i+1)+' · '+row.id+' · '+row.points+' pts · '+(row.ms/1000).toFixed(2)+' s';
        if(kind==='campaign' && level<=profile.Unlocked){
          const race=document.createElement('button');race.textContent='Race';
          race.onclick=async()=>{
            try{
              const {tape}=await api('ghost/'+row.id+'?level='+level+'&mode='+mode+'&sort='+sort);
              close();window.echoPlayer.local('RaceLocal',[level,mode,tape].join('|'));
            }catch(e){message(e.message);}
          };
          entry.appendChild(race);
        }
        $('main').appendChild(entry);
      }
      message(result.length?note||'Verified scores · same computer only':'No verified finishes in this category.');
    }
    $('#kind').onchange=()=>{
      const kind=$('#kind').value;
      $('#vault').disabled=kind==='weekly' || kind==='daily';
      $('#mode').disabled=kind!=='campaign';
      if(kind!=='campaign')$('#mode').selectedIndex=1;
      if(kind==='daily')$('#vault').value=(window.echoHubDay%10)+1;
      list().catch(e=>message(e.message));
    };
    $('#sort').onchange=()=>list().catch(e=>message(e.message));
    $('#find').onclick=()=>list().catch(e=>message(e.message));
    $('#backup').onclick=()=>api('save','PUT',profile).then(()=>message('Profile saved on this computer.')).catch(e=>message(e.message));
    $('#restore').onclick=async()=>{
      try{
        const json=await api('save');
        if(confirm('Replace stars, gear and records with the local backup?')){
          close();window.echoPlayer.local('RestoreLocal',JSON.stringify(json));
        }
      }catch{message('No backup found for this ID.');}
    };
    try{const me=await api('me');$('b').textContent=me.id;window.echoHubDay=me.day;await list();}catch(e){message(e.message);}
  };
})();
