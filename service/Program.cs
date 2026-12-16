using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.FileProviders;
using EchoHeist;
using static Database;

var builder=WebApplication.CreateBuilder(args);
var config=builder.Configuration;
string listen=config["ECHO_LISTEN"]??"http://127.0.0.1:8787";
string origin=(config["ECHO_ORIGIN"]??listen).TrimEnd('/');
var external=new Uri(origin);
if(!external.IsLoopback && external.Scheme!="https")throw new InvalidOperationException("Use HTTPS for an external origin.");
builder.WebHost.UseUrls(listen);
builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=110000);
builder.Services.AddRateLimiter(o=>{
    o.RejectionStatusCode=429;
    o.GlobalLimiter=PartitionedRateLimiter.Create<HttpContext,string>(c=>{
        string path=c.Request.Path;
        bool guarded=path=="/api/redeem"||path=="/api/guest"||path=="/api/provider";
        return RateLimitPartition.GetFixedWindowLimiter((guarded?"join:":"regular:")+c.Connection.RemoteIpAddress,
            _=>new FixedWindowRateLimiterOptions{PermitLimit=guarded?25:360,Window=TimeSpan.FromMinutes(1)});
    });
});
var providers=new ProviderLogin(builder,origin);
var app=builder.Build();
string root=Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"../Builds"));
string game=config["ECHO_WEB"]??Path.Combine(root,"EchoWeb");
using var db=new Database(config["ECHO_DATA"]??Path.Combine(root,"local-hub"));
bool local=external.IsLoopback;
var options=new JsonSerializerOptions{IncludeFields=true};
string Who(HttpContext c)=>(string)c.Items["id"];
object Me(string id)=>db.Me(id,providers.Enabled.Contains("Google"),providers.Enabled.Contains("Apple"));
app.Use(async (c,next)=>{
    var req=c.Request;
    bool loop=local && (req.Host.Host=="127.0.0.1"||req.Host.Host=="localhost") && req.Host.Port==external.Port;
    if(!loop && !string.Equals(req.Host.Value,external.Authority,StringComparison.OrdinalIgnoreCase)){c.Response.StatusCode=403;return;}
    if(!local)req.Scheme="https"; // External listener is behind the configured TLS terminator.
    c.Response.Headers["X-Content-Type-Options"]="nosniff";
    c.Response.Headers["Referrer-Policy"]="no-referrer";
    c.Response.Headers["X-Frame-Options"]="DENY";
    if(req.Path.StartsWithSegments("/api")){
        c.Response.Headers.CacheControl="no-store";
        if(req.Path.Value?.Split('/').ElementAtOrDefault(2)?.ToLowerInvariant() is
           "save" or "ghost" or "board" or "race" or "challenge" or "challenges"){
            if(req.Headers["X-Echo-Rules"].ToString()!=HeistRules.Version.ToString()){
                c.Response.StatusCode=426;
                await c.Response.WriteAsJsonAsync(new {code="update_required",rules=HeistRules.Version});return;
            }
        }
        if(req.Headers.TryGetValue("Origin",out var o) && o!=req.Scheme+"://"+req.Host){c.Response.StatusCode=403;return;}
    }
    await next();
});
app.UseRateLimiter();
app.Use(async(c,next)=>{
    if(c.Request.Path.StartsWithSegments("/api") && c.Request.Path!="/api/guest" && c.Request.Path!="/api/redeem"){
        string auth=c.Request.Headers.Authorization.ToString();
        if(!auth.StartsWith("Bearer ")||auth.Length!=71||!auth[7..].All(Uri.IsHexDigit)){c.Response.StatusCode=401;return;}
        lock(db){
            var id=db.User(auth[7..]);
            if(id==null){c.Response.StatusCode=401;return;}
            c.Items["id"]=id;
        }
    }
    await next();
});
providers.Map(app,db);
app.MapGet("/health",()=>Results.Ok(new{game="Echo Heist",version="1.6.0"}));
app.MapPost("/api/guest",()=>db.Write(()=>{var id=db.NewPlayer();return Results.Ok(new{id,token=db.Login(id)});}));
app.MapGet("/api/me",(HttpContext c)=>{lock(db)return Results.Ok(Me(Who(c)));});
app.MapPost("/api/checkin",(HttpContext c)=>db.Write(()=>{
    int day=HeistRules.Today;var id=Who(c);
    db.Exec("UPDATE players SET streak=CASE WHEN login=$0-1 THEN streak+1 ELSE 1 END,login=$0,loginTotal=loginTotal+1 WHERE id=$1 AND login<$0",day,id);
    return Results.Ok(Me(id));
}));
app.MapPut("/api/profile",(HttpContext c,Identity input)=>{
    string name=input.Name?.Trim()??"";
    if(name.Length<3||name.Length>16||name.Any(ch=>!char.IsAsciiLetterOrDigit(ch)&&ch!=' '&&ch!='-'&&ch!='_')||input.Avatar<0||input.Avatar>5)return Results.BadRequest();
    lock(db){
        db.Exec("UPDATE players SET name=$0,avatar=$1 WHERE id=$2",name,input.Avatar,Who(c));
        return Results.Ok(Me(Who(c)));
    }
});
app.MapPost("/api/code",(HttpContext c,Entry input)=>{
    bool recovery=input.Code=="recovery";
    string code=Key(recovery?16:8);
    lock(db)db.Exec(recovery?"UPDATE players SET recovery=$0,recoveryUntil=$1 WHERE id=$2":"UPDATE players SET invite=$0,inviteUntil=$1 WHERE id=$2",Hash(code),Now+(recovery?31536000:600),Who(c));
    return Results.Ok(new{code});
});
app.MapPost("/api/redeem",(Entry input)=>db.Write<IResult>(()=>{
    string hash=Hash((input.Code??"").Trim().ToUpperInvariant());
    var id=db.Val("SELECT id FROM players WHERE (invite=$0 AND inviteUntil>=$1) OR (recovery=$0 AND recoveryUntil>=$1)",hash,Now);
    if(id==null)return Results.BadRequest();
    if(db.Exec("UPDATE players SET recovery=NULL,invite=NULL WHERE recovery=$0",hash)>0)db.Exec("DELETE FROM sessions WHERE id=$0",id);
    else db.Exec("UPDATE players SET invite=NULL WHERE id=$0",id);
    return Results.Ok(new{id,token=db.Login(id)});
}));
app.MapDelete("/api/account",(HttpContext c)=>{
    lock(db)db.Exec("DELETE FROM players WHERE id=$0",Who(c));
    return Results.NoContent();
});
app.MapGet("/api/save",(HttpContext c)=>{
    lock(db){
        var id=Who(c);var raw=db.Val("SELECT save FROM players WHERE id=$0",id);
        if(raw==null)return Results.NotFound();
        c.Response.Headers.ETag="\""+db.Val("SELECT rev FROM players WHERE id=$0",id)+"\"";
        return Results.Content(raw,"application/json");
    }
});
app.MapPut("/api/save",(HttpContext c,JsonElement json)=>{
    var raw=json.GetRawText();
    if(json.ValueKind!=JsonValueKind.Object||raw.Length>18000||!json.TryGetProperty("Best",out _)||!json.TryGetProperty("Gear",out _))return Results.BadRequest();
    try{
        var p=json.Deserialize<HeistProfile>(options);
        if(p==null || !p.Valid || p.Routes.Any(n=>n<0||n>Vault.Count) || p.Stars.Any(n=>n<0||n>3) ||
           p.Credits<0||p.Pin<0||p.Pin>24 || p.LegacyRuns is { Length: >0 } && (p.LegacyRuns.Length!=15||p.LegacyMillis?.Length!=15||p.LegacyRoutes?.Length!=15||p.LegacyRoutes.Any(n=>n<0||n>10)))return Results.BadRequest();
    }catch(JsonException){return Results.BadRequest();}
    var etag=c.Request.Headers.IfMatch.ToString().Trim('"');
    if(!int.TryParse(etag,out int rev))rev=-1;
    if(rev<0)return Results.StatusCode(428);
    lock(db){
        if(db.Exec("UPDATE players SET save=$0,rev=rev+1 WHERE id=$1 AND rev=$2",raw,Who(c),rev)==0)return Results.Conflict();
        c.Response.Headers.ETag="\""+db.Val("SELECT rev FROM players WHERE id=$0",Who(c))+"\"";
    }
    return Results.NoContent();
});
Competition.Map(app,db);
if(Directory.Exists(game)){
    app.UseStaticFiles(new StaticFileOptions{FileProvider=new PhysicalFileProvider(game),ServeUnknownFileTypes=true});
    app.MapGet("/",()=>Results.Content(File.ReadAllText(Path.Combine(game,"index.html")).Replace("</body>","<script src='/hub.js'></script></body>"),"text/html"));
}
app.MapGet("/hub.js",()=>Results.File(Path.Combine(app.Environment.ContentRootPath,"hub.js"),"application/javascript"));
app.Run();
record Identity(string Name,int Avatar);
