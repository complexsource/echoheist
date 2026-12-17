using System;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Linq;
using EchoHeist;

[System.Runtime.Versioning.SupportedOSPlatform("browser")]
public static partial class EchoCheck
{
    public static void Main() {}
    [JSExport] public static int Version() => HeistRules.Version;
    [JSExport] public static int Week(int day) => HeistProfile.WeekOf(day);
    [JSExport] public static int Daily(int day) => HeistRules.DailyVault(day);
    [JSExport] public static int Weekly(int week,int leg) => HeistRules.WeeklyVault(week,leg);

    static readonly JsonSerializerOptions options = new(){IncludeFields=true};
    [JSExport] public static bool Valid(string raw)
    {
        try {
            var p=JsonSerializer.Deserialize<HeistProfile>(raw,options);
            return p!=null && p.Valid && p.Routes.All(n=>n>=0 && n<=Vault.Count) && p.Stars.All(n=>n>=0 && n<=3)
                && p.Credits>=0 && p.Pin>=0 && p.Pin<=HeistProfile.Badges.Length && p.Medals>=0
                && (p.LegacyRuns is not { Length: >0 } || (p.LegacyRuns.Length==15 && p.LegacyMillis?.Length==15
                    && p.LegacyRoutes?.Length==15 && p.LegacyRoutes.All(n=>n>=0 && n<=10)));
        } catch(JsonException) {return false;}
    }
    // The legacy deck editor ends on the roof. Its reference inputs must end there too.
    static readonly Lazy<string[]> guides=Load("FieldRoutes"), fieldEdits=Load("FieldEdits");
    static Lazy<string[]> Load(string name)=>new(()=>{
        using var reader=new System.IO.StreamReader(typeof(EchoCheck).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd().Trim().Split('\n').Select(s=>s.Trim()).ToArray();
    });
    [JSExport] public static string Geometry(int level,string raw){
        if(level<1 || level>Vault.Count)return "";
        try{
            var map=new RunnerGame(level,1,false,JsonSerializer.Deserialize<VaultLayout>(raw,options)).Map;
            return JsonSerializer.Serialize(new {
                rooms=map.Rooms?.Select(c=>new {form=c.Form,reverse=c.Dir<0,pulse=c.Pulse,beast=c.Beast,
                    x=c.At(c.HazardX),y=c.HazardY,floor=c.Floor,spawn=c.At(1340),altitude=c.Y-245}),
                decks=map.Deck.Select(d=>new {left=d.L,right=d.R,y=d.Y}),
                ladders=map.Ladders.Select(l=>new {x=l.X,top=l.Top,bottom=l.Bottom}),
                crystals=map.Gems.Select(g=>new {x=g.X,deck=g.Floor}),
                hazards=map.Traps.Select(t=>new {x=t.X,deck=t.Deck})
            });
        }catch(Exception e) when(e is JsonException || e is ArgumentException){return "";}
    }
    // Reconstruct both a completed race and a rival frozen mid-run.
    [JSExport] public static string Arena(int level,string raw){
        if(level<1 || level>Vault.Count || raw==null || raw.Length>76800)return "";
        byte[] stream;
        try{stream=Convert.FromBase64String(raw);}catch(FormatException){return "";}
        if(stream.Length%4!=0 || stream.Length>4*HeistRules.TapeLimit)return "";
        var sim=new RunnerGame(level,1,false);
        for(int i=0;i<stream.Length;i+=4){
            if(sim.Failed || sim.Won || stream[i]==255 || stream[i+1]==255 || stream[i+2]>15 || stream[i+3]!=0)return "";
            HeistRules.Apply(sim,BitConverter.ToInt32(stream,i));
            if(!sim.Playing)return "";
        }
        return $"{sim.Score}|{sim.Count}|{(sim.Won && sim.Open?1:sim.Failed?2:0)}";
    }
    [JSExport] public static string Review(int level,int mode,string tape){
        if(level<1 || level>Vault.Count || mode<0 || mode>2 || string.IsNullOrEmpty(tape) || tape.Length>86400)return "";
        return Simulate(new RunnerGame(level,mode),tape,true);
    }
    [JSExport] public static string FieldReplay(int level,string raw,string tape,bool trace){
        if(level<1 || level>Vault.Count || raw.Length>8192 || tape.Length>86400)return "";
        try{
            var layout=JsonSerializer.Deserialize<VaultLayout>(raw,options);
            var sim=new RunnerGame(level,1,false,layout);
            if(tape.Length==0)tape=layout?.format==2?DistrictGuide.Record(level,1,layout):
                sim.Map.Custom?CourseGuide(level,raw):!sim.Authored && level<=fieldEdits.Value.Length?
                fieldEdits.Value[level-1]:guides.Value[level-1];
            return Simulate(sim,tape,trace);
        }catch(Exception e) when(e is JsonException || e is ArgumentException){return "";}
    }
    // Convert the editor's route into ordinary 60 Hz inputs. Only the separate
    // replay from the initial state determines whether the route can publish.
    static string CourseGuide(int level,string raw){
        var layout=JsonSerializer.Deserialize<VaultLayout>(raw,options);
        var inputs=new int[HeistRules.TapeLimit];
        for(int strategy=0;strategy<3;strategy++){
            var g=new RunnerGame(level,1,false,layout);
            int length=0;
            while(!g.Failed && !g.Won && length<3600){
                int floor=g.Ground;
                bool up=g.Climbing>=0,jump=false,dash=false;
                float direction=0;
                if(floor>=0){
                    bool roof=floor==g.Map.Roof;
                    bool pickup=!roof && !g.Gems[floor].Taken;
                    int goal=roof?g.Map.Beacon:pickup?g.Gems[floor].X:floor==g.ExitDeck?g.Exit:g.Ladders[floor].X;
                    float distance=goal-g.X;
                    up=!roof && !pickup && Math.Abs(distance)<31 && (floor!=g.ExitDeck || g.Ascending);
                    if(!up){
                        direction=Math.Clamp(distance/60f,-1f,1f);
                        if(strategy>0 && !roof && Math.Abs(distance)>80){
                            var row=layout.rows[floor];
                            bool ahead(float x)=>x!=0 && (x-g.X)*direction>0 && Math.Abs(x-g.X)<120;
                            if(ahead(row.hazard) || g.Bots.Any(b=>b.Deck==floor && ahead(b.X))){
                                dash=strategy==2 && g.DashCooldown<=0;jump=!dash;
                            }
                        }
                    }
                }else if(!up)direction=Math.Sign(g.Vx);
                int input=HeistRules.Pack(direction,up?-1:0,jump?1:dash?2:0,jump || floor<0);
                inputs[length++]=input;
                HeistRules.Apply(g,input);
            }
            if(g.Won)return HeistRules.Encode(inputs,length);
        }
        return "";
    }
    [JSExport] public static string Verify(int level,int mode,string kind,int today,string tape)
    {
        if(level<1 || level>Vault.Count || mode<0 || mode>2)return "";
        return Simulate(new RunnerGame(level,mode,kind=="daily"){Day=today,Weekly=kind=="relay"},tape,false);
    }
    static string Simulate(RunnerGame sim,string tape,bool trace){
        var inputs=new int[HeistRules.TapeLimit];
        int length=HeistRules.Decode(tape,inputs);
        if(length<=0)return "";
        var positions=trace?new System.Collections.Generic.List<int[]>():null;
        for(int j=0;j<length;j++){
            if(sim.Failed || sim.Won)return "";
            HeistRules.Apply(sim,inputs[j]);
            if(!sim.Playing)return "";
            if(trace && (j%30==0 || j==length-1))positions.Add(new[]{j,(int)Math.Round(sim.X),(int)Math.Round(sim.Y)});
        }
        if(!sim.Won || sim.Failed || !sim.Open)return "";
        if(trace)return JsonSerializer.Serialize(new {chapter=sim.Level,revision=sim.RuleSet,rooms=sim.RoomsSolved,relics=sim.TrialSecrets,powers=sim.PowerMask,interactions=sim.CounterMask,points=sim.Score,ms=(int)Math.Round(sim.Clock*1000),positions});
        return $"{sim.Score}|{(int)Math.Round(sim.Clock*1000)}|{(sim.Hits==0?1:0)}|{(sim.Replays>0?1:0)}|{HeistRules.Encode(inputs,length)}";
    }
}
