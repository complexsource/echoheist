'use strict';
// One complete, immutable pack per engine build. A failed install keeps the previous pack intact.
const scope=self.registration.scope;
const build=new URL(self.location.href).searchParams.get('v');
const prefix='echo-heist:'+scope+':',current=prefix+build;
const index=new URL('./',scope).href;
self.addEventListener('install',event=>event.waitUntil((async()=>{
  const response=await fetch(index,{cache:'no-cache'});
  if(!response.ok)throw Error('Offline index unavailable');
  const html=await response.clone().text();
  const files=[...new Set(html.match(/Build\/[a-f0-9]{32}\.(?:loader\.js|(?:data|wasm|framework\.js)\.unityweb)/g))];
  const shell=/runner\.js\?v=([\d.]+)/.exec(html)?.[1];
  const expected=files.map(file=>file.slice(6,38)).sort().join('-')+'-'+shell;
  if(files.length!==4||!shell||expected!==build)throw Error('Build changed during install');
  // Multiple links and the loading screen share an icon. Cache.addAll rejects duplicate URLs.
  const assets=new Set(['rooftops.webp','icon.png','maskable.png','game.webmanifest','Barlow-SemiBold.ttf','BarlowCondensed-Bold.ttf',...Array.from({length:5},(_,i)=>'vault-score-'+(i+1)+'.wav'),...files,
     ...(html.match(/(?:icon\.png|runner\.(?:css|js))\?v=[\d.]+/g)||[])]);
  if(html.includes("src='/hub.js'"))assets.add('hub.js');
  const cache=await caches.open(current);
  await cache.addAll(Array.from(assets,file=>new Request(new URL(file,scope),{cache:file.startsWith('Build/')?'force-cache':'no-cache'})));
  await cache.put(index,response);
  await self.skipWaiting();
})()));
self.addEventListener('activate',event=>event.waitUntil((async()=>{
  for(const name of await caches.keys())if(name.startsWith(prefix)&&name!==current)await caches.delete(name);
  await self.clients.claim();
})()));
self.addEventListener('fetch',event=>{
  const req=event.request;
  if(req.method!=='GET'||!req.url.startsWith(scope))return;
  const path=new URL(req.url).pathname.slice(new URL(scope).pathname.length);
  if(!path||path==='index.html'){
    event.respondWith(fetch(req,{cache:'no-cache'}).then(async res=>res.ok?res:(await caches.match(index))||res).catch(()=>caches.match(index)));
  }else if(/^(Build\/[a-f0-9]{32}\.|vault-score-[1-5]\.wav$|runner\.|hub\.js|Barlow|icon\.png|maskable\.png|rooftops\.webp|game\.webmanifest)/.test(path)){
    event.respondWith(caches.open(current).then(async c=>(await c.match(req))||fetch(req)));
  }
});
