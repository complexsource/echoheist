using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;
using ShadowRunner;

var builder=WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:8787");
builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=96000);
var app=builder.Build();
var root=Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"../Builds"));
var game=Path.Combine(root,"EchoWeb");
var data=Path.Combine(root,"local-hub");
Directory.CreateDirectory(data);
var file=Path.Combine(data,"scores-v"+HeistRules.Version+".json");
var scores=File.Exists(file)?JsonSerializer.Deserialize<List<Score>>(File.ReadAllText(file)):new List<Score>();
var gate=new object();
var options=new JsonSerializerOptions{IncludeFields=true};
void Store(string name,string value){
    lock(gate){File.WriteAllText(name+".new",value);File.Move(name+".new",name,true);}
}
app.Use(async (ctx,next)=>{
    string host=ctx.Request.Host.Host;
    if(host!="127.0.0.1" && host!="localhost"){ctx.Response.StatusCode=403;return;}
    if(ctx.Request.Path.StartsWithSegments("/api")){
        ctx.Response.Headers.CacheControl="no-store";
        if(ctx.Request.Headers.TryGetValue("Origin",out var o) && o!="http://"+ctx.Request.Host){ctx.Response.StatusCode=403;return;}
        string auth=ctx.Request.Headers.Authorization.ToString();
        if(!auth.StartsWith("Bearer ") || auth.Length!=71 || !auth[7..].All(Uri.IsHexDigit)){ctx.Response.StatusCode=401;return;}
        ctx.Items["id"]=Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(auth[7..])))[..16];
    }
    await next();
});
string Who(HttpContext c)=>(string)c.Items["id"];
app.MapGet("/api/me",(HttpContext c)=>Results.Ok(new{id=Who(c),day=HeistRules.Today}));
app.MapGet("/api/save",(HttpContext c)=>{
    string path=Path.Combine(data,Who(c)+".json");
    lock(gate)return File.Exists(path)?Results.Content(File.ReadAllText(path),"application/json"):Results.NotFound();
});
app.MapPut("/api/save",(HttpContext c,JsonElement json)=>{
    string raw=json.GetRawText();
    if(json.ValueKind!=JsonValueKind.Object || raw.Length>18000 || !json.TryGetProperty("Best",out _) || !json.TryGetProperty("Gear",out _))return Results.BadRequest();
    try{
        var p=json.Deserialize<HeistProfile>(options);
        if(p==null || !p.Valid || p.Routes.Any(n=>n<0 || n>10) || p.Stars.Any(n=>n<0 || n>3))return Results.BadRequest();
    }catch(JsonException){return Results.BadRequest();}
    Store(Path.Combine(data,Who(c)+".json"),raw);return Results.NoContent();
});
app.MapPost("/api/race",(HttpContext c,Submission run)=>{
    bool day=run.Kind=="daily",relay=run.Kind=="relay";
    if(run.Level<1 || run.Level>10 || run.Mode<0 || run.Mode>2 || !day && !relay && run.Kind!="campaign")return Results.BadRequest();
    int today=HeistRules.Today,week=HeistProfile.WeekOf(today);
    if((day || relay) && (run.Day!=today || run.Mode!=1) ||
        day && run.Level!=HeistRules.DailyVault(today) ||
        relay && (run.Leg<0 || run.Leg>=3 || run.Level!=HeistRules.WeeklyVault(week,run.Leg)))return Results.BadRequest();
    var inputs=new int[HeistRules.TapeLimit];
    int length=HeistRules.Decode(run.Tape,inputs);
    var sim=new RunnerGame(run.Level,run.Mode,day){Day=today,Weekly=relay};
    for(int j=0;j<length;j++){
        if(sim.Failed || sim.Won)return Results.BadRequest();
        HeistRules.Apply(sim,inputs[j]);
        if(!sim.Playing)return Results.BadRequest();
    }
    if(!sim.Won || sim.Failed || !sim.Open)return Results.BadRequest();
    var row=new Score(Who(c),run.Level,run.Mode,run.Kind,day?today:relay?week:0,sim.Score,(int)Math.Round(sim.Clock*1000),HeistRules.Encode(inputs,length));
    lock(gate){
        bool changed=false;
        // Each leg counts once. Replaying a leg cannot rewrite the combined weekly score.
        if(relay){
            int next=scores.Count(s=>s.Id==row.Id && s.Period==week && s.Kind=="relay");
            if(run.Leg>next)return Results.BadRequest();
            if(run.Leg==next){scores.Add(row);changed=true;}
        }else{
            void Keep(bool fast){
                var old=scores.Find(s=>s.Id==row.Id && s.Level==row.Level && s.Mode==row.Mode && s.Kind==row.Kind && s.Period==row.Period && s.Fast==fast);
                if(old!=null && (fast ? row.Ms>old.Ms || row.Ms==old.Ms && row.Points<=old.Points :
                    row.Points<old.Points || row.Points==old.Points && row.Ms>=old.Ms))return;
                if(old!=null)scores.Remove(old);
                scores.Add(row with { Fast=fast });changed=true;
            }
            Keep(false);Keep(true);
        }
        if(changed)Store(file,JsonSerializer.Serialize(scores));
    }
    return Results.Ok(new{row.Points,row.Ms});
});
app.MapGet("/api/board",(int level,int mode,string kind,string friend,string sort="points")=>{
    bool aggregate=kind=="weekly",fast=sort=="time";
    int period=kind=="daily"?HeistRules.Today:aggregate || kind=="relay"?HeistProfile.WeekOf(HeistRules.Today):0;
    lock(gate){
        var rows=scores.Where(s=>s.Kind==(aggregate?"relay":kind) && s.Period==period && (aggregate || s.Level==level)
            && s.Mode==mode && (friend=="" || s.Id==friend) && s.Fast==(fast && !aggregate && kind!="relay"));
        if(aggregate)rows=rows.GroupBy(s=>s.Id).Where(g=>g.Count()==3)
            .Select(g=>new Score(g.Key,0,1,"weekly",period,g.Sum(s=>s.Points),g.Sum(s=>s.Ms),""));
        return (fast?rows.OrderBy(s=>s.Ms).ThenByDescending(s=>s.Points):rows.OrderByDescending(s=>s.Points).ThenBy(s=>s.Ms))
            .Take(20).Select(s=>new{s.Id,s.Points,s.Ms}).ToArray();
    }
});
app.MapGet("/api/ghost/{id}",(string id,int level,int mode,string sort="points")=>{
    lock(gate){
        var s=scores.Find(s=>s.Fast==(sort=="time") && s.Kind=="campaign" && s.Level==level && s.Mode==mode && s.Id==id);
        return s==null?Results.NotFound():Results.Ok(new{s.Tape});
    }
});
if(Directory.Exists(game)){
    app.UseStaticFiles(new StaticFileOptions{FileProvider=new PhysicalFileProvider(game),ServeUnknownFileTypes=true});
    app.MapGet("/",()=>Results.Content(File.ReadAllText(Path.Combine(game,"index.html")).Replace("</body>","<script src='/hub.js'></script></body>"),"text/html"));
}
app.MapGet("/hub.js",()=>Results.File(Path.Combine(app.Environment.ContentRootPath,"hub.js"),"application/javascript"));
app.Run();
record Submission(int Level,int Mode,string Kind,int Day,int Leg,string Tape);
record Score(string Id,int Level,int Mode,string Kind,int Period,int Points,int Ms,string Tape,bool Fast=false);
