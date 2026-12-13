import {now,query} from './db.mjs';

const areas=new Map([['google','sign-in'],['registration','registration'],['email','sign-in'],['save','cloud save'],['race','replays'],['duel','friend races'],['tournaments','tournaments'],['wallet','wallet'],['content','content'],['measurement','measurement']]);
const buckets=new Map();
let writing=null;
function merge(map,row){
  const key=row.minute+'-'+row.area,old=map.get(key);
  if(!old){map.set(key,row);return;}
  old.requests+=row.requests;old.errors+=row.errors;old.rejected+=row.rejected;
  old.slow+=row.slow;old.total_ms+=row.total_ms;old.peak_ms=Math.max(old.peak_ms,row.peak_ms);
}
export function observe(req,res,next){
  if(!req.path.startsWith('/api/') && !req.path.startsWith('/admin/data/'))return next();
  const area=req.path.startsWith('/admin/')?'dashboard':areas.get(req.path.split('/')[2])||'other API';
  const began=performance.now();
  res.once('finish',()=>{
    const ms=Math.round(performance.now()-began);
    merge(buckets,{minute:Math.floor(now()/60)*60,area,requests:1,errors:Number(res.statusCode>=500),rejected:Number(res.statusCode>=400&&res.statusCode<500),
      slow:Number(ms>=1000),total_ms:ms,peak_ms:ms});
  });
  next();
}
export async function flushHealth(){
  if(writing)return writing;
  if(!buckets.size)return;
  const data=[...buckets.values()];buckets.clear();
  writing=(async()=>{
    try{
      const fields=['minute','area','requests','errors','rejected','slow','total_ms','peak_ms'];
      await query('INSERT INTO service_minutes('+fields.join(',')+') VALUES '+data.map(()=>'(?,?,?,?,?,?,?,?)').join(',')+
        ' ON DUPLICATE KEY UPDATE '+fields.slice(2,-1).map(k=>k+'='+k+'+VALUES('+k+')').join(',')+',peak_ms=GREATEST(peak_ms,VALUES(peak_ms))',data.flatMap(r=>fields.map(k=>r[k])));
    }catch(err){
      const cutoff=now()-3600;
      for(const r of data)if(r.minute>=cutoff)merge(buckets,r);
      throw err;
    }finally{writing=null}
  })();
  return writing;
}
export async function healthDesk(){
  await flushHealth();
  const since=now()-3600;
  const rows=await query('SELECT area,SUM(requests) requests,SUM(errors) errors,SUM(rejected) rejected,SUM(slow) slow,ROUND(SUM(total_ms)/SUM(requests)) mean,MAX(peak_ms) peak FROM service_minutes WHERE minute>=? GROUP BY area ORDER BY errors DESC,requests DESC',[since]);
  const alerts=rows.filter(r=>r.errors>=3 || r.requests>=10&&r.slow/r.requests>=0.1).map(r=>({area:r.area,reason:r.errors>=3?'Repeated server errors':'At least 10% of requests took a second or longer'}));
  const faults=await query(`SELECT platform,build,COUNT(DISTINCT stream) devices,
    SUM(kind='exception') exceptions,SUM(kind='interrupted') interrupted,MAX(occurred) recent
    FROM gameplay_events WHERE occurred>=? AND kind IN ('exception','interrupted')
    GROUP BY platform,build ORDER BY recent DESC LIMIT 30`,[now()-86400]);
  const [duels]=await query(`SELECT COUNT(*) rooms,COUNT(IF(starts=0,1,NULL)) waiting,
    COUNT(IF(starts>0 AND a_time>0 AND b_time>0,1,NULL)) finished
    FROM (SELECT starts,a_time,b_time FROM friend_duels WHERE expires>?
      UNION ALL SELECT starts,0,0 FROM arena_rooms WHERE expires>?) rooms`,[now(),now()]);
  return {since,at:now(),rows,alerts,faults,duels};
}
