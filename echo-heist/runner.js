'use strict';
window.echoPlayer=(()=>{
  const el=id=>document.getElementById(id);
  const frame=el('frame'), canvas=el('game');
  let instance,audio;
  const effects=[];
  const durations=[.105,.11,.23,.26,.15,.22,.38,.074,.28,.054,.069,.38,.252,.147,.083,.175,.32,.245,.048];
  const bands=[5400,1050,2900,1450,470,200,3100,300,4100,650,2350,1650,6110,970,410,235,720,2350,2600];
  function unlock(){
    if(!(window.AudioContext||window.webkitAudioContext))return;
    try{
      if(!audio)audio=new (window.AudioContext||window.webkitAudioContext)();
      if(audio.state==='suspended'||audio.state==='interrupted')audio.resume().catch(()=>{});
    }catch{}
  }
  function feedback(id,sound,vibrate){
    if(vibrate && navigator.vibrate)try{navigator.vibrate(id===5?36:id===6?22:id===11?14:8);}catch{}
    if(!sound || !audio || audio.state!=='running')return;
    const length=durations[id];if(!length)return;
    if(!effects[id]){
      const buffer=audio.createBuffer(1,Math.ceil(audio.sampleRate*length),audio.sampleRate);
      const data=buffer.getChannelData(0);
      for(let i=0;i<data.length;i++){
        const t=i/data.length,env=(id===2||id===3)?Math.sin(t*Math.PI)*(1-t):(1-t)*(1-t);
        const volume=id===9||id===10?.071:id===18?.105:id===5||id===7?.41:.30;
        data[i]=(2*Math.random()-1)*Math.min(1,i*.022)*env*volume;
      }
      effects[id]=buffer;
    }
    const s=audio.createBufferSource(),f=audio.createBiquadFilter();
    f.type='bandpass';f.frequency.value=bands[id];
    f.Q.value=id===0?4:id===18?.7:1.4;
    f.frequency.exponentialRampToValueAtTime(id===0?7900:id===1?3500:id===3?5300:id===18?850:142,audio.currentTime+length);
    s.buffer=effects[id];s.connect(f).connect(audio.destination);s.onended=()=>{s.disconnect();f.disconnect();};s.start();
  }
  function pause(){if(instance)instance.SendMessage('Echo Heist','Suspend');}
  function fit(){
    const s=getComputedStyle(document.body);
    // WebKit can report the old visual viewport for the first frames after rotation.
    const vw=innerWidth, vh=innerHeight;
    const w=Math.max(1,vw),h=Math.max(1,vh);
    // The canvas paints under the cutouts. Only Unity's interaction layer uses the insets.
    window.echoInsets=[parseFloat(s.paddingLeft)/w,parseFloat(s.paddingTop)/h,
                       parseFloat(s.paddingRight)/w,parseFloat(s.paddingBottom)/h];
    frame.style.width=w+'px';frame.style.height=h+'px';
    el('rotate').hidden=vw>=vh;
    if(vw<vh)pause();
  }
  function failed(err){
    console.error(err);el('loading').hidden=false;
    el('message').textContent='Could not load the vault. Check your connection and WebGL 2 support.';
    el('reload').hidden=false;
  }
  function boot(source,config){
    let settle,w=innerWidth,h=innerHeight;
    function resize(){
      w=innerWidth;h=innerHeight;
      fit();clearTimeout(settle);settle=setTimeout(fit,260);
    }
    resize();addEventListener('resize',resize);
    // Budget the backing store on tablet-size and high-density touch displays.
    if(navigator.maxTouchPoints){
      const width=Math.max(innerWidth,innerHeight);
      config.devicePixelRatio=Math.min(config.devicePixelRatio,Math.max(1,1720/Math.max(1,width)));
    }
    window.visualViewport?.addEventListener('resize',resize);
    matchMedia('(orientation:portrait)').addEventListener('change',resize);
    addEventListener('orientationchange',resize);
    setInterval(()=>{if(!document.hidden && (w!==innerWidth || h!==innerHeight))resize();},500);
    document.addEventListener('visibilitychange',()=>{
      if(document.hidden){pause();audio?.suspend().catch(()=>{});}
      else resize();
    });
    addEventListener('pageshow',resize);
    addEventListener('pagehide',pause);addEventListener('blur',pause);
    for(const type of ['touchstart','pointerdown','keydown'])addEventListener(type,unlock,{passive:true});
    canvas.addEventListener('contextmenu',e=>e.preventDefault());
    el('reload').onclick=()=>location.reload();
    // Start caching after first paint so the initial download stays on the critical path.
    function cachePlayer(){
      if(!('serviceWorker' in navigator) || !isSecureContext || window.echoHub)return;
      const build=/Build\/([a-f0-9]{32})\.loader/.exec(source);
      if(build)navigator.serviceWorker.register('./offline.js?v='+build[1],{scope:'./',updateViaCache:'none'})
        .catch(()=>{ /* Storage may be restricted. The online player remains available. */ });
    }
    const script=document.createElement('script');script.src=source;script.onerror=failed;
    script.onload=async()=>{
      // Unity uses a blocking alert for browsers without Web Audio. Keep the game playable.
      const original=window.alert;
      let silent=false;
      function unityAlert(message){
        if(message==='Web Audio API is not supported in this browser'){silent=true;return;}
        original.call(window,message);
      }
      window.alert=unityAlert;
      try{
        instance=await createUnityInstance(canvas,config,n=>{
          document.querySelector('progress').value=n;
          el('message').textContent=(n>.88?'Opening the vault':'Loading Echo Heist')+'   /   '+Math.round(n*100)+'%';
        });
        el('loading').hidden=true;canvas.focus({preventScroll:true});fit();cachePlayer();
        if(silent){
          const notice=document.createElement('div');
          notice.className='audio-notice';notice.setAttribute('role','status');
          notice.textContent='Audio unavailable on this browser';
          frame.appendChild(notice);setTimeout(()=>notice.remove(),2600);
        }
      }catch(err){failed(err);}
      finally{if(window.alert===unityAlert)window.alert=original;}
    };
    document.head.appendChild(script);
  }
  return {boot,feedback,status:{},local:(method,value)=>{
    if(location.hostname==='localhost'||location.hostname==='127.0.0.1')instance?.SendMessage('Echo Heist',method,value);
  }};
})();
