using EchoHeist;
using static Database;
static class Competition {
static string Who(HttpContext c)=>(string)c.Items["id"];
public static void Map(WebApplication app,Database db){
const int version=HeistRules.Version;
app.MapPost("/api/friend",(HttpContext c,Social action)=>db.Write<IResult>(()=>{
    string id=Who(c),other=(action.Id??"").ToUpperInvariant();
    if(id==other||db.Val("SELECT id FROM players WHERE id=$0",other)==null)return Results.BadRequest();
    if(action.Action=="remove"){
        db.Exec("DELETE FROM friends WHERE (a=$0 AND b=$1) OR (a=$1 AND b=$0)",id,other);
        db.Exec("DELETE FROM challenges WHERE (sender=$0 AND recipient=$1) OR (sender=$1 AND recipient=$0)",id,other);
    }else if(action.Action=="accept"){
        if(db.Exec("UPDATE friends SET confirmed=1 WHERE a=$0 AND b=$1",other,id)!=1)return Results.BadRequest();
    }else if(action.Action=="request"){
        if(db.Val("SELECT 1 FROM friends WHERE a=$0 AND b=$1",other,id)!=null)return Results.Conflict();
        if(int.Parse(db.Val("SELECT count(*) FROM friends WHERE a=$0 OR b=$0",id))>=100)return Results.StatusCode(429);
        db.Exec("INSERT OR IGNORE INTO friends(a,b) VALUES($0,$1)",id,other);
    }else return Results.BadRequest();
    return Results.NoContent();
}));
app.MapGet("/api/friends",(HttpContext c)=>{
    var id=Who(c);
    lock(db){
        var rows=db.Rows("""
          SELECT p.id,p.name,p.avatar,f.confirmed,f.a FROM friends f
          JOIN players p ON p.id=CASE WHEN f.a=$0 THEN f.b ELSE f.a END
          WHERE f.a=$0 OR f.b=$0 ORDER BY f.confirmed,f.b=$0 DESC,p.name
          """,r=>new{id=r.GetString(0),name=r.GetString(1),avatar=r.GetInt32(2),status=r.GetInt32(3)==1?"friend":r.GetString(4)==id?"sent":"invite"},id);
        return Results.Ok(new{rows});
    }
});
app.MapPost("/api/challenge",(HttpContext c,Social invite)=>{
    var id=Who(c);
    lock(db){
        if(!db.Friends(id,invite.Id))return Results.StatusCode(403);
        return db.Exec("""
          INSERT OR REPLACE INTO challenges SELECT id,$0,level,mode,points,ms,tape,$1,version FROM scores
          WHERE id=$2 AND level=$3 AND mode=$4 AND kind='campaign' AND version=$5 AND fast=0
          """,invite.Id,Now+604800,id,invite.Level,invite.Mode,version)==1?Results.NoContent():Results.NotFound();
    }
});
app.MapGet("/api/challenges",(HttpContext c)=>{
    lock(db){
        var rows=db.Rows("""
          SELECT sender,p.name,p.avatar,level,mode,points,ms FROM challenges JOIN players p ON p.id=sender
          WHERE recipient=$0 AND expires>$1 AND version=$2 ORDER BY expires DESC LIMIT 50
          """,r=>new{id=r.GetString(0),name=r.GetString(1),avatar=r.GetInt32(2),level=r.GetInt32(3),mode=r.GetInt32(4),points=r.GetInt32(5),ms=r.GetInt32(6)},Who(c),Now,version);
        return Results.Ok(new{rows});
    }
});
app.MapPost("/api/race",(HttpContext c,Submission run)=>{
    bool day=run.Kind=="daily",relay=run.Kind=="relay";
    if(run.Version!=version || run.Level<1 || run.Level>Vault.Count || run.Mode<0 || run.Mode>2 || !day && !relay && run.Kind!="campaign")return Results.BadRequest();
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

    string id=Who(c),tape=HeistRules.Encode(inputs,length);
    int ms=(int)Math.Round(sim.Clock*1000),period=day?today:relay?week:0;
    return db.Write<IResult>(()=>{
        bool changed=false;
        if(relay){
            int next=int.Parse(db.Val("SELECT count(*) FROM scores WHERE id=$0 AND kind='relay' AND period=$1 AND version=$2",id,week,version));
            if(run.Leg>next)return Results.BadRequest();
            if(run.Leg<next)return Results.Ok(new{points=sim.Score,ms,changed});
        }
        for(int fast=0;fast<=(relay?0:1);fast++){
            changed|=db.Exec("""
              INSERT INTO scores VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8,$9)
              ON CONFLICT DO UPDATE SET points=excluded.points,ms=excluded.ms,tape=excluded.tape
              WHERE ($8=0 AND (excluded.points>points OR (excluded.points=points AND excluded.ms<ms)))
              OR ($8=1 AND (excluded.ms<ms OR (excluded.ms=ms AND excluded.points>points)))
              """,id,run.Level,run.Mode,run.Kind,period,sim.Score,ms,tape,fast,version)>0;
        }
        if(changed)db.Exec("""
          INSERT INTO wins VALUES($0,$1,$2,$3,$4,$5) ON CONFLICT DO UPDATE SET clean=max(clean,excluded.clean),echo=max(echo,excluded.echo)
          """,id,today,run.Level,run.Kind,sim.Hits==0,sim.Replays>0);
        return Results.Ok(new{points=sim.Score,ms,changed});
    });
});
app.MapGet("/api/board",(HttpContext c,int level,int mode,string kind,string friend="",string sort="points",bool crew=false,bool details=false)=>{
    bool aggregate=kind=="weekly",fast=sort=="time";
    int period=kind=="daily"?HeistRules.Today:aggregate||kind=="relay"?HeistProfile.WeekOf(HeistRules.Today):0;
    if(kind is not ("campaign" or "weekly" or "daily" or "relay")||mode<0||mode>2)return Results.BadRequest();
    lock(db){
        var rows=db.Rows("""
          SELECT s.id,p.name,p.avatar,sum(s.points) AS pts,sum(s.ms) AS elapsed FROM scores s JOIN players p ON s.id=p.id
          WHERE kind=$0 AND period=$1 AND mode=$2 AND ($3 OR level=$4) AND fast=$5 AND version=$6 AND ($7='' OR s.id=$7)
          AND (NOT $8 OR s.id=$9 OR EXISTS(SELECT 1 FROM friends WHERE confirmed=1 AND ((a=$9 AND b=s.id) OR (b=$9 AND a=s.id))))
          GROUP BY s.id HAVING NOT $3 OR count(*)=3
          """+(fast?" ORDER BY elapsed,pts DESC,s.id":" ORDER BY pts DESC,elapsed,s.id")+" LIMIT 20",
          r=>new{id=r.GetString(0),name=r.GetString(1),avatar=r.GetInt32(2),points=r.GetInt32(3),ms=r.GetInt32(4)},
          aggregate?"relay":kind,period,mode,aggregate,level,fast&&!aggregate&&kind!="relay",version,friend,crew,Who(c));
        return details?Results.Ok(new{rows}):Results.Ok(rows.Select(r=>new{r.id,r.points,r.ms}));
    }
});
app.MapGet("/api/ghost/{id}",(HttpContext c,string id,int level,int mode,string sort="points",bool invite=false)=>{
    lock(db){
        var tape=invite?
            db.Val("SELECT tape FROM challenges WHERE sender=$0 AND recipient=$1 AND level=$2 AND mode=$3 AND expires>$4 AND version=$5",id,Who(c),level,mode,Now,version):
            db.Val("SELECT tape FROM scores WHERE id=$0 AND level=$1 AND mode=$2 AND kind='campaign' AND fast=$3 AND version=$4",id,level,mode,sort=="time",version);
        return tape==null?Results.NotFound():Results.Ok(new{tape});
    }
});
}
}
record Social(string Action,string Id,int Level=0,int Mode=1);
record Submission(int Level,int Mode,string Kind,int Day,int Leg,string Tape,int Version=HeistRules.Version);
