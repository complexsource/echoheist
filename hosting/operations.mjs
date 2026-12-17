import {levelCount,chapters} from './catalogue.mjs';
import {Router} from 'express';
import {check,hash,now,query,readReport,transaction} from './db.mjs';
import {registrationOpen,permitsMeasurement} from './registration.mjs';
import {googleSavesOpen,effective} from './eligibility.mjs';
import {policy} from './launch.mjs';

const types=new Set(['room_enter','room_exit','relic','balcony','first_power','exception','interrupted','welcome','choose_guest','choose_google','registered','performance','run_start','checkpoint','hit','echo_link','clear','fail','leave']);
const platforms=new Set(['ios','android','web','desktop']);
const activities=new Set(['campaign','daily','relay','practice']);
const hex=(value,length)=>typeof value==='string' && value.length===length && /^[A-Fa-f0-9]+$/.test(value);
const int=(v,lo,hi)=>Number.isInteger(v) && v>=lo && v<=hi;
const secondsPerDay=86400;

export function dateRange(parameters,clock=now()){
  const date=s=>new Date(s*1000).toISOString().slice(0,10);
  const read=str=>{
    check(typeof str==='string' && /^\d{4}-\d{2}-\d{2}$/.test(str));
    const t=Date.parse(str+'T00:00:00Z')/1000;
    check(Number.isFinite(t) && date(t)===str);return t;
  };
  const to=read(parameters.to??date(clock)),from=read(parameters.from??date(to-6*secondsPerDay));
  check(from<=to && to-from<90*secondsPerDay && to<=clock);
  return {from,to:to+secondsPerDay,first:date(from),last:date(to)};
}
export async function featureAvailability(providers){
  const p=effective(await policy());
  const google=providers.has('Google')&&googleSavesOpen();
  return {guest:registrationOpen(),google:registrationOpen()&&google,saves:p.accountAccess||registrationOpen()||google,
    rankings:p.socialAccess,events:p.eventAccess,purchases:p.purchases,advertising:p.advertising};
}

async function sessionPlayer(req){
  const auth=req.get('authorization');
  if(!auth)return null;
  const token=auth.match(/^Bearer ([A-F0-9]{64})$/)?.[1];check(token,401);
  const [row]=await query('SELECT id FROM sessions WHERE hash=? AND expires>?',[hash(token),now()]);
  check(row,401);return row.id;
}

export function measurementRoutes(limit){
  const api=Router();
  api.use('/api/measurement',limit(15));
  api.delete('/api/measurement',async(req,res)=>{
    const {stream}=req.body||{};check(hex(stream,64));
    const digest=hash(stream);
    await transaction(async q=>{
      await q('INSERT INTO erased_measurements(digest,expires) VALUES(?,?) ON DUPLICATE KEY UPDATE expires=VALUES(expires)',[digest,now()+31*secondsPerDay]);
      await q('DELETE FROM measurement_streams WHERE digest=?',[digest]);
    });
    res.sendStatus(204);
  });
  api.post('/api/measurement',async(req,res)=>{
    const {stream,events,consent}=req.body||{};
    check(consent===1 && hex(stream,64) && Array.isArray(events) && events.length>0 && events.length<=40);
    const time=now(),digest=hash(stream),player=await sessionPlayer(req);
    for(const e of events){
      check(e && hex(e.id,32) && types.has(e.kind) && platforms.has(e.platform) && activities.has(e.activity)
        && int(e.build,1,999999) && int(e.level,0,levelCount) && int(e.mode,0,2) && (int(e.zone,-1,64) || e.build>=35 && e.level>0 && int(e.zone,65,64+chapters[e.level-1].rooms.length))
        && (!['room_enter','room_exit','relic','balcony','first_power'].includes(e.kind) || e.zone>=65)
        && int(e.at,time-30*secondsPerDay,time+300) && hex(e.run,32)
        && Object.keys(e).every(k=>['id','kind','platform','activity','build','level','mode','zone','at','run','frames','elapsedMs','lateFrames','target'].includes(k)),422);
      if(e.kind==='performance')check(int(e.frames,1,10000)&&int(e.elapsedMs,1000,120000)&&int(e.lateFrames,0,e.frames)&&[30,60].includes(e.target),422);
    }
    await transaction(async q=>{
      await q('INSERT INTO measurement_streams(digest,player,last_seen) VALUES(?,?,?) ON DUPLICATE KEY UPDATE last_seen=VALUES(last_seen)',[digest,player,time]);
      const erased=await q('SELECT digest FROM erased_measurements WHERE digest=?',[digest]);
      check(!erased.length,410);
      const [s]=await q('SELECT player FROM measurement_streams WHERE digest=? FOR UPDATE',[digest]);
      check(!s.player || s.player===player,403);
      if(player)check(await permitsMeasurement(q,player),403);
      if(player&&!s.player)await q('UPDATE measurement_streams SET player=? WHERE digest=?',[player,digest]);
      const values=events.flatMap(e=>[digest,e.id,e.run,e.kind,e.platform,e.activity,e.build,e.level,e.mode,e.zone,e.at]);
      await q('INSERT INTO gameplay_events(stream,event_id,run_id,kind,platform,activity,build,level,mode,zone,occurred) VALUES '+
        events.map(()=>'(?,?,?,?,?,?,?,?,?,?,?)').join(',')+' ON DUPLICATE KEY UPDATE event_id=VALUES(event_id)',values);
      const samples=events.filter(e=>e.kind==='performance');
      if(samples.length)await q('INSERT INTO frame_samples(stream,event_id,occurred,platform,build,level,mode,target,frames,elapsed_ms,late_frames) VALUES '+samples.map(()=>'(?,?,?,?,?,?,?,?,?,?,?)').join(',')+' ON DUPLICATE KEY UPDATE event_id=VALUES(event_id)',samples.flatMap(e=>[digest,e.id,e.at,e.platform,e.build,e.level,e.mode,e.target,e.frames,e.elapsedMs,e.lateFrames]));
    });
    res.sendStatus(204);
  });
  return api;
}

export async function gameplayReport(args){return readReport(q=>gameplaySnapshot(args,q));}
async function gameplaySnapshot(args,query){
  const range=dateRange(args),terms=['occurred>=?','occurred<?'],values=[range.from,range.to];
  if(args.platform){check(platforms.has(args.platform));terms.push('platform=?');values.push(args.platform);}
  if(args.level){check(int(+args.level,1,levelCount));terms.push('level=?');values.push(+args.level);}
  if(args.build){check(int(+args.build,1,999999));terms.push('build=?');values.push(+args.build);}
  if(args.mode!==undefined && args.mode!==''){check(int(+args.mode,0,2));terms.push('mode=?');values.push(+args.mode);}
  const where=terms.join(' AND ');
  // Merge devices linked to one player, retaining distinct opted-in anonymous devices.
  const audience='IF(s.player IS NULL,CAST(e.stream AS BINARY),CAST(s.player AS BINARY))';
  const totals=await query('SELECT kind,COUNT(*) hits,COUNT(DISTINCT '+audience+') people FROM gameplay_events e JOIN measurement_streams s ON s.digest=e.stream WHERE '+where+' GROUP BY kind',values);
  const days=await query("SELECT FLOOR(occurred/86400) day,COUNT(DISTINCT "+audience+") people,SUM(kind='run_start') starts,SUM(kind='clear') clears FROM gameplay_events e JOIN measurement_streams s ON s.digest=e.stream WHERE "+where+" AND kind IN ('run_start','clear','fail','checkpoint','echo_link','hit','leave') GROUP BY day ORDER BY day",values);
  const zones=await query("SELECT level,zone,SUM(kind='hit') hits,SUM(kind='leave') exits,SUM(kind='echo_link') links,SUM(kind='checkpoint') visits,SUM(kind='room_enter') entries,SUM(kind='room_exit') finishes,SUM(kind='relic') relics,SUM(kind='balcony') shortcuts,SUM(kind='first_power') activations FROM gameplay_events WHERE "+where+" AND level>0 GROUP BY level,zone ORDER BY level,zone",values);
  const builds=await query('SELECT DISTINCT build FROM gameplay_events WHERE occurred>=? ORDER BY build DESC LIMIT 30',[range.from]);
  const previousArgs=[range.from-(range.to-range.from),range.from,...values.slice(2)];
  const previous=await query('SELECT kind,COUNT(*) hits,COUNT(DISTINCT '+audience+') people FROM gameplay_events e JOIN measurement_streams s ON s.digest=e.stream WHERE '+where+' GROUP BY kind',previousArgs);
  // The first observed run defines a cohort. A return may take place in another vault or mode.
  // Only include a player in a horizon after that full UTC day has elapsed.
  const filters=terms.slice(2).map(s=>'firsts.'+s).join(' AND ');
  const retention=await query(`WITH runs AS (
    SELECT ${audience} person,e.occurred,e.level,e.platform,e.build,e.mode,e.event_id,
      ROW_NUMBER() OVER(PARTITION BY ${audience} ORDER BY e.occurred,e.event_id,e.stream) rn
    FROM gameplay_events e JOIN measurement_streams s ON s.digest=e.stream WHERE kind='run_start'
  ), cohorts AS (
    SELECT firsts.person,FLOOR(firsts.occurred/86400) first_day FROM runs firsts
    WHERE firsts.rn=1 AND firsts.occurred>=? AND firsts.occurred<?${filters?' AND '+filters:''}
  ), activity AS (
    SELECT DISTINCT person,FLOOR(occurred/86400) play_day FROM runs
  ), horizons AS (SELECT 1 n UNION ALL SELECT 7 UNION ALL SELECT 30)
  SELECT horizons.n horizon,COUNT(c.person) eligible,COUNT(a.person) returned FROM horizons
  LEFT JOIN cohorts c ON c.first_day+horizons.n<FLOOR(?/86400)
  LEFT JOIN activity a ON a.person=c.person AND a.play_day=c.first_day+horizons.n
  GROUP BY horizons.n ORDER BY horizons.n`,[...values,now()]);
  const performance=await query('SELECT platform,build,target,COUNT(*) samples,ROUND(1000*SUM(frames)/SUM(elapsed_ms),1) fps,ROUND(100*SUM(late_frames)/SUM(frames),1) late FROM frame_samples WHERE '+where+' GROUP BY platform,build,target ORDER BY platform,build,target',values);
  return {from:range.first,to:range.last,asOf:now(),totals,previous,retention,performance,days,zones,builds:builds.map(b=>b.build)};
}
export async function playerHistory(id,cursor){
  check(hex(id,16));
  const after=cursor===undefined?null:typeof cursor==='string'&&/^(\d{1,12})\.([0-9a-f]{32})\.([0-9a-f]{64})$/i.exec(cursor);
  check(cursor===undefined||after,422);
  const boundary=after?` AND (e.occurred<? OR (e.occurred=? AND
    (e.event_id>? OR (e.event_id=? AND SHA2(s.digest,256)>?))))`:'';
  const args=after?[id,+after[1],+after[1],after[2],after[2],after[3]]:[id];
  const rows=await query(`SELECT e.occurred,e.kind,e.level,e.zone,e.platform,e.build,e.event_id,
    SHA2(s.digest,256) tie FROM gameplay_events e JOIN measurement_streams s ON s.digest=e.stream
    WHERE s.player=?${boundary} ORDER BY e.occurred DESC,e.event_id,tie LIMIT 101`,args);
  const last=rows[99];
  return {history:rows.slice(0,100).map(({event_id,tie,...event})=>event),
    nextHistory:rows.length>100?[last.occurred,last.event_id,last.tie].join('.'):null};
}
export async function playerDetail(id){
  check(hex(id,16));
  const [p]=await query(`SELECT p.id,COALESCE(r.username,p.name) name,p.created,p.lastSeen,p.rev,p.hidden,
    EXISTS(SELECT 1 FROM providers WHERE id=p.id AND provider='Google') google,
    EXISTS(SELECT 1 FROM player_registration WHERE player_id=p.id) registered
    FROM players p LEFT JOIN player_registration r ON r.player_id=p.id WHERE p.id=?`,[id]);
  check(p,404);
  const timeline=await playerHistory(id);
  const moderation=await query('SELECT atTime,hidden,reason FROM moderation WHERE player=? ORDER BY seq DESC LIMIT 20',[id]);
  const support=await query('SELECT actor,reason,occurred FROM support_actions WHERE player=? ORDER BY seq DESC LIMIT 20',[id]);
  return {player:p,...timeline,moderation,support};
}
