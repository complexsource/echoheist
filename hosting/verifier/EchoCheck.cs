using System;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Linq;
using ShadowRunner;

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
    [JSExport] public static string Verify(int level,int mode,string kind,int today,string tape)
    {
        var inputs=new int[HeistRules.TapeLimit];
        int length=HeistRules.Decode(tape,inputs);
        if(length<=0 || level<1 || level>10 || mode<0 || mode>2)return "";
        var sim=new RunnerGame(level,mode,kind=="daily"){Day=today,Weekly=kind=="relay"};
        for(int j=0;j<length;j++){
            if(sim.Failed || sim.Won)return "";
            HeistRules.Apply(sim,inputs[j]);
            if(!sim.Playing)return "";
        }
        if(!sim.Won || sim.Failed || !sim.Open)return "";
        return $"{sim.Score}|{(int)Math.Round(sim.Clock*1000)}|{(sim.Hits==0?1:0)}|{(sim.Replays>0?1:0)}|{HeistRules.Encode(inputs,length)}";
    }
}
