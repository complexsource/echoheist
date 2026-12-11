'use strict';
window.echoHeist = (() => {
  const el = id => document.getElementById(id);
  const frame = el('frame'), canvas = el('game'), pad = el('stick'), knob = pad.firstElementChild;
  const title = ['','Skyline Relay','Molten Vault'];
  const keys = new Set();
  let stick = null, axes = [0,0], commands = 0, level = 1, state = -1, previous = 0, lastPoints = -1;
  let audio, noticeUntil = 0, awake = false;
  // Read the original two-vault save key once. Keep its value intact for older installs.
  const get = key => { try { const saved=localStorage.getItem('echoheist.prototype.'+key); if(saved!==null) return saved; const legacy=localStorage.getItem('shadow.runner.'+key); if(legacy!==null) save(key,legacy); return legacy; } catch { return null; } };
  function save(key,value) { try { localStorage.setItem('echoheist.prototype.'+key,String(value)); } catch {} }
  let sound = get('sound') !== '0';
  function unlock() {
    if (!sound || !(window.AudioContext || window.webkitAudioContext)) return;
    try {
      if (!audio) audio = new (window.AudioContext || window.webkitAudioContext)();
      if (audio.state === 'suspended') audio.resume().catch(()=>{});
    } catch {}
  }
  // Short filtered noise bursts for impacts, footsteps and the thruster.
  function fx(id) {
    if (id === 4) notice('Patrol stunned');
    if (id === 5) notice('Hit!  Brief shield active');
    if (!audio || !sound || audio.state !== 'running') return;
    const length = [0.105,0.11,0.23,0.26,0.15,0.22,0.38,0.074,0.28][id];
    const b = audio.createBuffer(1,Math.ceil(audio.sampleRate*length),audio.sampleRate);
    const data=b.getChannelData(0);
    for (let i=0;i<data.length;i++) data[i]=(2*Math.random()-1)*Math.pow(1-i/data.length,2)*.26;
    const s=audio.createBufferSource(), f=audio.createBiquadFilter();
    f.type='bandpass';
    f.frequency.value=[5400,1050,2900,1450,470,200,3100,300,4100][id];
    f.Q.value=id===0?6:1.4;
    f.frequency.exponentialRampToValueAtTime(id===0?7900:142,audio.currentTime+length);
    s.buffer=b; s.connect(f).connect(audio.destination); s.start();
  }
  function centre() {
    stick=null; axes=[0,0]; knob.style.transform=''; pad.style.left=''; pad.style.bottom=''; pad.style.top='';
  }
  function clear() { centre(); keys.clear(); commands=0; }
  function send(n) { if (n>=8) clear(); commands|=n; }
  function suspend() { clear(); if(state===1) send(128); }
  let lastWidth, lastHeight;
  function size() {
    // WebKit can retain the pre-rotation visualViewport until the next gesture.
    const width=lastWidth=window.innerWidth, height=lastHeight=window.innerHeight;
    const portrait=width<height;
    if(portrait) suspend();
    el('rotate').hidden=!portrait;
    // Fit Safari's visual viewport and keep all four controls in the safe area.
    const css=getComputedStyle(document.body);
    const usableWidth=width-parseFloat(css.paddingLeft)-parseFloat(css.paddingRight);
    const usableHeight=height-parseFloat(css.paddingTop)-parseFloat(css.paddingBottom);
    const w=Math.min(usableWidth,usableHeight*1672/941);
    frame.style.width=w+'px'; frame.style.height=w*941/1672+'px';
    frame.style.left=(width+parseFloat(css.paddingLeft)-parseFloat(css.paddingRight))/2+'px';
    frame.style.top=(height+parseFloat(css.paddingTop)-parseFloat(css.paddingBottom))/2+'px';
  }
  document.body.style.padding='env(safe-area-inset-top,0px) env(safe-area-inset-right,0px) env(safe-area-inset-bottom,0px) env(safe-area-inset-left,0px)';
  size();
  window.addEventListener('resize',size);
  window.visualViewport?.addEventListener('resize',size);
  document.addEventListener('visibilitychange',()=>{if(document.hidden)suspend();});
  window.addEventListener('blur',suspend);
  document.addEventListener('contextmenu',e=>e.preventDefault());
  document.addEventListener('gesturestart',e=>e.preventDefault(),{passive:false});
  window.addEventListener('pointerdown',unlock,true);
  canvas.addEventListener('pointerdown',e=>{
    if(state>1 || state<0) return;
    e.preventDefault();
    const r=frame.getBoundingClientRect(), x=e.clientX-r.left, y=e.clientY-r.top;
    if(x<.43*r.width && y>.47*r.height && !stick){
      stick={id:e.pointerId,x:e.clientX,y:e.clientY,r:r.width*.036};
      canvas.setPointerCapture(e.pointerId);
      pad.style.left=(x-r.width*.053)+'px'; pad.style.top=(y-r.width*.053)+'px'; pad.style.bottom='auto';
    } else send(1);
  });
  canvas.addEventListener('pointermove',e=>{
    if(!stick || e.pointerId!==stick.id)return;
    const x=e.clientX-stick.x,y=e.clientY-stick.y,d=Math.hypot(x,y),r=Math.max(stick.r,d);
    axes=d<stick.r*.12?[0,0]:[x/r,y/r];
    knob.style.transform='translate('+axes[0]*stick.r*.83+'px,'+axes[1]*stick.r*.83+'px)';
  });
  for(const ev of ['pointerup','pointercancel','lostpointercapture']) {
    canvas.addEventListener(ev,e=>{if(e.pointerId===stick?.id) centre();});
  }
  for(const [id,action] of [['dash',2],['echo',4]]) {
    el(id).addEventListener('pointerdown',e=>{e.preventDefault(); send(action);});
    el(id).addEventListener('click',e=>{if(!e.detail)send(action);});
  }
  const keyMap={Space:1,ShiftLeft:2,ShiftRight:2,KeyE:4,Escape:8,KeyP:8,KeyR:16,Digit1:32,Digit2:64};
  const moveKeys=['KeyA','KeyD','KeyW','KeyS','ArrowRight','ArrowLeft','ArrowUp','ArrowDown'];
  window.addEventListener('keydown',e=>{
    if(!(e.code in keyMap) && !moveKeys.includes(e.code) || e.ctrlKey || e.metaKey || e.altKey) return;
    e.preventDefault(); if(e.repeat)return;
    unlock(); keys.add(e.code);
    if(keyMap[e.code]) send(keyMap[e.code]);
  },true);
  window.addEventListener('keyup',e=>keys.delete(e.code),true);
  function read() {
    if(lastWidth!==innerWidth || lastHeight!==innerHeight) size();
    const pressed=(a,b)=>Number(keys.has(a)||keys.has(b));
    const x=stick?axes[0]:pressed('KeyD','ArrowRight')-pressed('KeyA','ArrowLeft');
    const y=stick?axes[1]:pressed('KeyS','ArrowDown')-pressed('KeyW','ArrowUp');
    const value=Math.round(x*127+127)|(Math.round(y*127+127)<<8)|(commands<<16);
    commands=0;
    return value;
  }
  function display(id,text){ if(el(id).textContent!==text)el(id).textContent=text; }
  function notice(message,ms=1050) {
    display('notice',message); el('notice').style.opacity='1'; noticeUntil=performance.now()+ms;
  }
  const fmt = n => n.toLocaleString('en-US');
  function timer(id,value,max){
    const b=el(id).querySelector('b'), label=value>0?(Math.ceil(value*max*10)/10).toFixed(1):'';
    if(b.textContent!==label){ b.textContent=label; el(id).classList.toggle('cooling',!!label); }
  }
  function hud(next,score,count,mode,dash,echo,hits,elapsed,chain,stars){
    if(!awake){ awake=true; el('loading').hidden=true; el('hud').hidden=false; }
    const total=next===1?8:10;
    if(mode!==state || next!==level){
      state=mode; level=next;
      display('number','0'+level); display('name',title[level].toUpperCase());
      el('overlay').hidden=mode<2; el('help').hidden=mode===3;
      el('hud').hidden=mode>=2; el('notice').style.opacity='0';
      if(mode===0) {
        previous=0; lastPoints=-1;
        notice(level===1?'Drag to run  ·  Tap to jump  ·  Collect every crystal':'Ride the lift  ·  Climb with the stick',4000);
      }
      if(mode>=2){
        clear();
        const win=mode===3, record=+(get('best'+level)||0);
        if(win && score>record)save('best'+level,score);
        display('eyebrow','0'+level+'   /   '+title[level]);
        display('heading',win?(level===1?'RELAY COMPLETE':'VAULT CLEARED'):'PAUSED');
        display('stars',win?'★'.repeat(stars)+'☆'.repeat(3-stars):'');
        display('stats',win?fmt(score)+' pts   ·   '+elapsed.toFixed(1)+' s   ·   '+hits+' hits   ·   '+(score>record?'New best':'Best '+fmt(record)):
          'Best '+fmt(record)+' pts   ·   '+count+' / '+total+' crystals');
        display('resume',win?(level===1?'NEXT LEVEL':'PLAY AGAIN'):'RESUME');
        display('swap',win && level===1?'Skyline Relay':title[3-level]);
        display('sound',sound?'Sound on':'Sound off');
      }
    }
    if(mode>=2) return;
    if(count!==previous || score!==lastPoints){
      display('count',count+' / '+total); display('score',fmt(score));
      if(count>previous){
        el('gems').animate?.([{transform:'translateX(-50%) scale(1.12)'},{transform:'translateX(-50%) scale(1)'}],{duration:260});
        if(count===total) notice('Portal open!  Reach the green gate',3500);
        else if(chain>=2) notice('×'+chain+' crystal streak',850);
      }
      previous=count; lastPoints=score;
    }
    if(performance.now()>noticeUntil)el('notice').style.opacity='0';
    timer('dash',dash,1.1); timer('echo',echo,5);
  }
  el('level').onclick=el('pause').onclick=()=>send(8);
  el('resume').onclick=()=>send(state===3?(level===1?64:16):8);
  el('retry').onclick=()=>send(16);
  el('swap').onclick=()=>send(state===3 && level===1?32:level===1?64:32);
  el('sound').onclick=()=>{sound=!sound;save('sound',+sound);unlock();display('sound',sound?'Sound on':'Sound off');};
  el('reload').onclick=()=>location.reload();
  function fail(error){
    console.error(error);el('loading').hidden=false;el('reload').hidden=false;
    display('message','Could not start. Check your connection and reload in Safari.');
    document.querySelector('progress').hidden=true;
  }
  canvas.addEventListener('webglcontextlost',()=>fail('Graphics context lost'));
  function boot(url,config){
    const script=document.createElement('script');
    script.src=url; script.onerror=fail;
    script.onload=()=>createUnityInstance(canvas,config,value=>{
      document.querySelector('progress').value=value;
      display('message',value<.9?'Loading  '+Math.round(value*100)+'%':'Preparing the rooftops…');
    }).catch(fail);
    document.body.appendChild(script);
  }
  return {read,hud,fx,boot};
})();
