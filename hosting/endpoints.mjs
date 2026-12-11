// The game and API are two hostnames on a single Hostinger web app.
// Keep the original origin usable for installed players and browser-local saves.
const game = new URL('https://echoheist.cxsource.tech');
const api = new URL('https://apiechoheist.cxsource.tech');
const previous = new URL('https://play.cxsource.tech');
const methods = new Set(['GET','POST','PUT','DELETE']);
const headers = new Set(['authorization','content-type','if-match','if-none-match','x-unity-version']);

export function endpoints(configured) {
  const source = new URL(configured);
  const local = ['127.0.0.1','localhost'].includes(source.hostname);
  if(source.href!==source.origin+'/' || (!local && source.protocol!=='https:') ||
      (local && !['https:','http:'].includes(source.protocol)))throw Error('Use a bare HTTPS game origin');
  const hosted = source.origin===game.origin || source.origin===previous.origin;
  const origin = hosted ? game : source;
  const backend = hosted ? api : source;
  const accepted = new Set(hosted ? [game.host, api.host, previous.host] : [source.host]);
  if(local)accepted.add('localhost'+(source.port?':'+source.port:''));

  function routes(req,res,next) {
    const host=req.get('host')?.toLowerCase();
    if(!accepted.has(host))return res.sendStatus(403);
    const requestOrigin=origin.protocol+'//'+host;
    if(!local && !req.secure && req.path!=='/health'){
      if(req.method==='GET'||req.method==='HEAD')return res.redirect(308,requestOrigin+req.originalUrl);
      return res.sendStatus(403);
    }
    const apiHost=hosted && host===api.host;
    const player=/^\/api(?:\/|$)/.test(req.path);
    const auth=/^\/(?:signin|callback)(?:\/|$)/.test(req.path);
    if(apiHost && !player && !auth && req.path!=='/health')return res.sendStatus(404);
    if(player || auth || /^\/(admin|delete-account|health)(\/|$)/.test(req.path)){
      res.set('Cache-Control','no-store');
      const from=req.get('origin');
      if(apiHost && player){
        res.vary('Origin');
        if(from===game.origin){
          res.set({'Access-Control-Allow-Origin':game.origin,'Access-Control-Expose-Headers':'ETag'});
          if(req.method==='OPTIONS'){
            const requested=(req.get('access-control-request-headers')||'').toLowerCase().split(',').map(v=>v.trim()).filter(Boolean);
            if(!methods.has(req.get('access-control-request-method')) || !requested.every(h=>headers.has(h)))return res.sendStatus(403);
            res.set({'Access-Control-Allow-Methods':[...methods].join(', '),
                     'Access-Control-Allow-Headers':[...headers].join(', '),'Access-Control-Max-Age':'600'});
            return res.sendStatus(204);
          }
          return next();
        }
      }
      if(from && from!==requestOrigin && !req.path.startsWith('/callback/'))return res.sendStatus(403);
      if(hosted && !apiHost && req.method==='GET' && /^\/signin\/(Google|Apple)$/.test(req.path))
        return res.redirect(302,api.origin+req.path);
      if(hosted && host===previous.host && req.method==='GET' && /^\/(admin|delete-account)(\/|$)/.test(req.path))
        return res.redirect(302,game.origin+req.originalUrl);
    }
    next();
  }
  return {origin,backend,local,routes};
}
