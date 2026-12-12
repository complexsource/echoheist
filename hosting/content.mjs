import {Router} from 'express';
import {check,now,query,transaction} from './db.mjs';

const channels=/^[a-z][a-z0-9-]{2,39}$/;
const locales=/^[a-z]{2,3}(?:-[A-Z]{2})?$/;
const platforms=['all','ios','android','web','desktop'];
const number=(n,low,high)=>Number.isSafeInteger(n)&&n>=low&&n<=high;
function clean(v,min,max){
  check(typeof v==='string' && v.trim().length>=min && v.length<=max && !/[<>\p{Cc}]/u.test(v),422);
  return v.trim();
}
function payload(input,rules){
  check(input && ['news','practice','hint','mission'].includes(input.kind) && platforms.includes(input.platform),422);
  check(number(input.start,0,4102444800) && number(input.end,input.start+1,4102444800) && number(input.minBuild,24,999999),422);
  check(number(input.level,input.kind==='news'?0:1,input.kind==='news'?0:10),422);
  check(input.copy && typeof input.copy==='object' && Object.hasOwn(input.copy,'en') && Object.keys(input.copy).length<=12,422);
  const copy=Object.create(null);
  for(const [lang,v] of Object.entries(input.copy)){
    check(locales.test(lang) && v && typeof v==='object',422);
    copy[lang]={title:clean(v.title,2,52),body:clean(v.body,3,220)};
  }
  const result={kind:input.kind,level:input.level,start:input.start,end:input.end,minBuild:input.minBuild,platform:input.platform,copy};
  if(input.kind==='mission'){
    const {goal,days,coins}=input;
    check(input.platform==='all'&&input.minBuild===24 && ['clear','clean','echo'].includes(goal)&&number(days,1,31)&&number(coins,1,1000),422);
    check(Math.floor((input.end-1)/86400)-Math.floor(input.start/86400)+1>=days,422);
    Object.assign(result,{goal,days,coins});
  }
  if(input.layout){
    check(input.kind==='practice' && Array.isArray(input.layout.edits) && input.layout.edits.length<=32,422);
    const edits=input.layout.edits.map(e=>{
      check(e && ['crystal','ladder','hazard','left','right'].includes(e.kind) && number(e.index,0,128) && number(e.x,0,1672),422);
      return {kind:e.kind,index:e.index,x:e.x};
    });
    const proof=input.proof||'';check(typeof proof==='string' && proof.length<=12000,422);
    const layout={edits};check(rules.Geometry(input.level,JSON.stringify(layout)),422);
    Object.assign(result,{layout,proof,rules:rules.Version()});
  }
  return result;
}
export async function contentDesk(id){
  if(id)check(typeof id==='string'&&channels.test(id));
  const rows=await query(`SELECT c.id,c.revision,c.live,c.changed,r.payload FROM content_channels c
    JOIN content_revisions r ON r.channel=c.id AND r.revision=c.revision ORDER BY c.changed DESC,c.id`);
  const history=id?await query('SELECT revision,payload,created,editor FROM content_revisions WHERE channel=? ORDER BY revision DESC LIMIT 40',[id]):[];
  const changes=await query('SELECT channel,revision,action,editor,reason,changed FROM content_actions '+(id?'WHERE channel=? ':'')+'ORDER BY seq DESC LIMIT 40',id?[id]:[]);
  return {rows:rows.map(r=>({...r,payload:JSON.parse(r.payload)})),history:history.map(r=>({...r,payload:JSON.parse(r.payload)})),changes,asOf:now()};
}
function conflicts(a,b){
  return a.kind!=='news' && a.kind===b.kind && a.level===b.level && a.start<b.end && b.start<a.end &&
    (a.platform==='all'||b.platform==='all'||a.platform===b.platform);
}
export async function editContent(body,operator,rules){
  const {id,action,revision,live,reason}=body||{};
  check(typeof id==='string' && channels.test(id) && ['draft','publish','withdraw'].includes(action));
  check(number(revision,0,1000000) && (live===null || number(live,1,revision)));
  const note=clean(reason,3,140),draft=action==='draft'?payload(body.payload,rules):null;
  // All content publications share this single transactional lock. An overlapping
  // schedule cannot pass validation in a second editor's transaction.
  return transaction(async q=>{
    await q('INSERT INTO content_lock(id) VALUES(1) ON DUPLICATE KEY UPDATE id=VALUES(id)');
    if(draft && revision===0){
      const [size]=await q('SELECT COUNT(*) n FROM content_channels');check(size.n<200,409);
      await q('INSERT INTO content_channels(id,revision,changed) VALUES(?,0,?) ON DUPLICATE KEY UPDATE id=VALUES(id)',[id,now()]);
    }
    const [row]=await q('SELECT revision,live FROM content_channels WHERE id=? FOR UPDATE',[id]);
    check(row && row.revision===revision && row.live===live,409);
    let target=body.target;
    if(draft){
      target=revision+1;
      await q('INSERT INTO content_revisions(channel,revision,payload,editor,created) VALUES(?,?,?,?,?)',[id,target,JSON.stringify(draft),operator,now()]);
      await q('UPDATE content_channels SET revision=?,changed=? WHERE id=?',[target,now(),id]);
    }else if(action==='withdraw'){
      check(live!==null,409);target=live;
      await q('UPDATE content_channels SET live=NULL,changed=? WHERE id=?',[now(),id]);
    }else{
      check(number(target,1,revision) && target!==live,409);
      const [r]=await q('SELECT payload FROM content_revisions WHERE channel=? AND revision=?',[id,target]);check(r,404);
      const selected=JSON.parse(r.payload);check(selected.end>now(),422);
      const [started]=await q('SELECT 1 FROM mission_days WHERE channel=? LIMIT 1',[id]);
      if(started){
        const prior=await q("SELECT v.payload FROM content_actions a JOIN content_revisions v ON v.channel=a.channel AND v.revision=a.revision WHERE a.channel=? AND a.action='publish' ORDER BY a.seq DESC LIMIT 1",[id]);
        const frozen=JSON.parse(prior[0].payload);
        check(['kind','level','start','end','goal','days','coins'].every(k=>selected[k]===frozen[k]),409);
      }
      if(selected.layout)check(selected.rules===rules.Version() && rules.FieldReplay(selected.level,JSON.stringify(selected.layout),selected.proof,false),422);
      const others=await q('SELECT r.payload FROM content_channels c JOIN content_revisions r ON r.channel=c.id AND r.revision=c.live WHERE c.id<>?',[id]);
      check(!others.some(x=>conflicts(selected,JSON.parse(x.payload))),409);
      await q('UPDATE content_channels SET live=?,changed=? WHERE id=?',[target,now(),id]);
    }
    await q('INSERT INTO content_actions(channel,revision,action,editor,reason,changed) VALUES(?,?,?,?,?,?)',[id,target,action,operator,note,now()]);
    return {id,action,revision:draft?target:revision,live:draft?live:action==='withdraw'?null:target};
  });
}
export function contentRoutes(limit){
  const r=Router();
  r.get('/api/content',limit(30),async(req,res)=>{
    const {platform,locale='en'}=req.query,build=Number(req.query.build);
    check(platforms.slice(1).includes(platform)&&typeof locale==='string'&&locales.test(locale)&&number(build,1,999999));
    const rows=await query('SELECT c.id,c.live revision,r.payload FROM content_channels c JOIN content_revisions r ON r.channel=c.id AND r.revision=c.live ORDER BY c.changed DESC,c.id');
    const at=now(),items=[];
    for(const row of rows){
      const p=JSON.parse(row.payload);
      if(at<p.start||at>=p.end||build<p.minBuild||!['all',platform].includes(p.platform))continue;
      const copy=p.copy[locale]||p.copy[locale.split('-')[0]]||p.copy.en;
      const detail=p.kind==='mission' && copy===p.copy.en?{...copy,body:copy.body+' · '+p.days+' UTC day(s) · '+p.coins+' event coins'}:copy;
      items.push({id:row.id,revision:row.revision,kind:p.kind,level:p.level,start:p.start,end:p.end,layout:p.layout,rules:p.rules,...detail});
    }
    res.json({at,items});
  });
  return r;
}
