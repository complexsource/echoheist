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
            return p!=null && p.Valid && p.Routes.All(n=>n>=0 && n<=10) && p.Stars.All(n=>n>=0 && n<=3)
                && p.Credits>=0 && p.Pin>=0 && p.Pin<=24
                && (p.LegacyRuns is not { Length: >0 } || (p.LegacyRuns.Length==15 && p.LegacyMillis?.Length==15
                    && p.LegacyRoutes?.Length==15 && p.LegacyRoutes.All(n=>n>=0 && n<=10)));
        } catch(JsonException) {return false;}
    }
    static readonly Lazy<string[]> guides=new(()=>{
        using var reader=new System.IO.StreamReader(typeof(EchoCheck).Assembly.GetManifestResourceStream("FieldRoutes")!);
        return reader.ReadToEnd().Trim().Split('\n').Select(s=>s.Trim()).ToArray();
    });
    [JSExport] public static string Geometry(int level,string raw){
        if(level<1 || level>10)return "";
        try{
            var map=new Vault(level);JsonSerializer.Deserialize<VaultLayout>(raw,options)?.Apply(map);
            return JsonSerializer.Serialize(new {
                decks=map.Deck.Select(d=>new {left=d.L,right=d.R,y=d.Y}),
                ladders=map.Ladders.Select(l=>new {x=l.X,top=l.Top,bottom=l.Bottom}),
                crystals=map.Gems.Select(g=>new {x=g.X,deck=g.Floor}),
                hazards=map.Traps.Select(t=>new {x=t.X,deck=t.Deck})
            });
        }catch(Exception e) when(e is JsonException || e is ArgumentException){return "";}
    }
    [JSExport] public static string Review(int level,int mode,string tape){
        if(level<1 || level>10 || mode<0 || mode>2 || string.IsNullOrEmpty(tape) || tape.Length>86400)return "";
        return Simulate(new RunnerGame(level,mode),tape,true);
    }
    [JSExport] public static string FieldReplay(int level,string raw,string tape,bool trace){
        if(level<1 || level>10 || raw.Length>8192 || tape.Length>86400)return "";
        try{
            var sim=new RunnerGame(level,1,false,JsonSerializer.Deserialize<VaultLayout>(raw,options));
            if(tape.Length==0)tape=guides.Value[level-1];
            return Simulate(sim,tape,trace);
        }catch(Exception e) when(e is JsonException || e is ArgumentException){return "";}
    }
    [JSExport] public static string Verify(int level,int mode,string kind,int today,string tape)
    {
        if(level<1 || level>10 || mode<0 || mode>2)return "";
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
        if(trace)return JsonSerializer.Serialize(new {points=sim.Score,ms=(int)Math.Round(sim.Clock*1000),positions});
        return $"{sim.Score}|{(int)Math.Round(sim.Clock*1000)}|{(sim.Hits==0?1:0)}|{(sim.Replays>0?1:0)}|{HeistRules.Encode(inputs,length)}";
    }
}
