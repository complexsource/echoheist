import express from 'express';
import { rateLimit } from 'express-rate-limit';
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { query,init,cleanup,required,check,pool } from './db.mjs';
import { accounts } from './accounts.mjs';
import { competition } from './competition.mjs';
import { admin } from './admin.mjs';
import { providers } from './providers.mjs';
import {privacy,releaseGuard} from './launch.mjs';

const dir=import.meta.dirname;
const fromHere=(...p)=>resolve(dir,...p);
const web=fromHere(process.env.ECHO_WEB||'web');
const runtime=fromHere(process.env.ECHO_RUNTIME||'runtime','wwwroot','main.mjs');
const origin=new URL(required('ECHO_ORIGIN'));
const local=['127.0.0.1','localhost'].includes(origin.hostname);
if(!local&&origin.protocol!=='https:')throw Error('External game URLs require TLS');
if(origin.href!==origin.origin+'/')throw Error('Only a bare origin is supported');
const {default:rules}=await import(pathToFileURL(runtime).href);
const html=(await readFile(resolve(web,'index.html'),'utf8')).replace('</body>',"<script src='/hub.js'></script></body>");
await init();
const app=express();
app.disable('x-powered-by');
app.disable('etag');
app.enable('case sensitive routing');
if(!local)app.set('trust proxy',Number(process.env.PROXY_HOPS||1));
const limit=max=>rateLimit({windowMs:60000,limit:max,standardHeaders:'draft-7',legacyHeaders:false});
app.use((req,res,next)=>{
  res.set({'X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer','X-Frame-Options':'DENY'});
  if(!local)res.set('Strict-Transport-Security','max-age=86400');
  const host=req.get('host')?.toLowerCase();
  check(host===origin.host||local&&host==='localhost:'+origin.port,403);
  if(!local&&!req.secure&&req.path!=='/health'){
    if(req.method==='GET'||req.method==='HEAD')return res.redirect(308,origin.origin+req.originalUrl);
    return res.sendStatus(403);
  }
  if(/^\/(api|admin|signin|callback|health)(\/|$)/.test(req.path)){
    res.set('Cache-Control','no-store');
    if(!req.path.startsWith('/callback/')&&req.headers.origin)check(req.headers.origin===origin.protocol+'//'+host,403);
  }
  next();
});
app.get('/health',async(req,res)=>{
  await query('SELECT 1');
  res.json({game:'Echo Heist',version:'1.0.0',rules:rules.Version()});
});
app.use(['/api/guest','/api/provider','/api/redeem','/signin','/callback'],limit(25));
app.use('/api',limit(360),express.json({limit:110000,inflate:false}));
app.use('/api/race',limit(90));
app.use('/delete-account',privacy(origin,limit));
app.use(['/api','/signin','/callback'],releaseGuard(origin));
const identity=providers(origin);
app.use('/api',accounts(rules,identity.enabled));
app.use(identity.routes);
app.use('/api',competition(rules));
app.use('/admin',admin(rules,origin,limit));
app.use('/admin',express.static(fromHere('dist'),{index:'index.html'}));
app.get(['/','/index.html'],(req,res)=>res.set('Cache-Control','no-cache').type('html').send(html));
app.get('/hub.js',(req,res)=>res.type('js').send('window.echoHub=true;'));
app.get('/favicon.ico',(req,res)=>res.sendFile(resolve(web,'icon.png')));
app.use('/Build',express.static(resolve(web,'Build'),{immutable:true,maxAge:'1y',index:false}));
app.use(express.static(web,{index:false,maxAge:0}));
app.use((req,res)=>res.sendStatus(404));
app.use((err,req,res,next)=>{
  if(res.headersSent)return next(err);
  const status=err.status>=400&&err.status<=499?err.status:500;
  if(status===500)console.error('Server error',err.code||err.name);
  res.sendStatus(status);
});
const server=app.listen(Number(process.env.PORT||3000),local?'127.0.0.1':'0.0.0.0',()=>console.log('Echo Heist ready',origin.origin));
const sweep=()=>cleanup().catch(e=>console.error('Cleanup failed',e.code));
sweep();
setInterval(sweep,3600000).unref();
for(const signal of ['SIGINT','SIGTERM'])process.once(signal,()=>server.close(async()=>{await pool.end();process.exit(0);}));
