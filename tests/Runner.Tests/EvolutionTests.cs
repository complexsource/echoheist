using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using EchoHeist;

internal static class EvolutionTests {
    static void Need(bool ok,string reason){if(!ok)throw new Exception("Evolution: "+reason);}
    static void Move(RunnerGame g,float x=1,float y=0,int cmd=0){
        HeistRules.Apply(g,HeistRules.Pack(x*g.RouteDirection,y,cmd,true));
    }
    static void SealTiming(RunnerGame g){
        g.Mode=1;g.PhaseAge=180;
        Need(g.Aftershock,"follow-up warning "+g.Level);
        g.Mode=0;
        Need(!g.Aftershock,"no surprise strike on Easy");
        if(g.Zone!=0)return;
        g.Mode=2;g.PhaseAge=4+g.TellTicks;g.BossAim=g.Along;g.Dash=.14f;
        int before=g.Score;
        Move(g);
        Need(g.SealCounter && g.Score==before+80 && g.Score==g.ReceiptTotal,"timed defence");
        g.PhaseAge=4+g.TellTicks;g.BossAim=g.Along;g.Dash=.14f;
        Move(g);
        Need(g.Score==before+80,"no repeat defence points");
        g.PhaseAge=180;
        Need(!g.Aftershock,"defence cancels follow-up");
    }
    static void SecondRing(RunnerGame g){
        int before=g.Score;
        g.X=g.Axis(g.RareU);g.Y=g.Horizon-g.RareY;g.Vx=g.Vy=0;
        Move(g,0);
        Need(!g.RareLive && g.Score==before+150 && g.Score==g.ReceiptTotal,"ring payment "+g.Level);
        Move(g,0);Need(g.Score==before+150,"duplicate ring payment");
        Need(g.Recover(true) && g.Score==before+150 && !g.RareLive,"ring retry "+g.Level);
    }
    static void Gallery(RunnerGame g){
        int n=g.Level,part=g.PassageIndex;
        for(int i=0;i<18 && !g.Underpass;i++)Move(g,-1,1);
        Need(g.Underpass,"gallery ingress "+n);
        bool ring=false;
        for(int i=0;i<300 && g.Underpass;i++){
            if(!ring && g.RareLive){SecondRing(DistrictTests.Reload(g));ring=true;}
            Move(g,1,g.Wet?-1:0,g.Along>532 && g.Ground>=0?1:0);
        }
        Need(ring && g.Inside && !g.Underpass && g.PassageIndex==part && g.Stashed && g.TrialSecrets==1 &&
            g.Score==g.ReceiptTotal,"gallery return "+n);
        int score=g.Score;
        Need(g.Recover(true) && g.Stashed && g.Score==score,"relic checkpoint "+n);
        for(int i=0;i<52;i++)Move(g,-1,1);
        Need(!g.Underpass && g.TrialSecrets==1,"duplicate secret "+n);
    }
    static void Safety(RunnerGame g){
        int n=g.Level,i=g.PassageIndex;
        Need(g.Recover(true) && g.Inside && g.PassageIndex==i && !g.TrialOpen && g.Lives==-1,"retry "+n);
        for(int step=0;step<700 && g.Inside && i==g.PassageIndex;step++){
            int cmd=DistrictGuide.Cross(g);
            HeistRules.Apply(g,cmd);
        }
        Need(g.Hits==0 && (!g.Inside || g.PassageIndex!=i) && g.ReceiptTotal==g.Score,"retry route "+n+"/"+i);
    }
    static void Power(RunnerGame g){
        // Only control inputs after restoring an actual tick, including the extra leap.
        var bit=1<<((int)g.Gear-1);
        if(g.Gear==Gift.Leap){Move(g,1,0,1);for(int k=0;k<9;k++)Move(g);Move(g,1,0,1);}
        else if(g.Gear==Gift.Burst || g.Gear==Gift.Frost)Move(g,1,0,2);
        else if(g.Gear==Gift.Anchor)Move(g,1,0,4);
        else for(int k=0;k<100 && g.ToolReady;k++)Move(g,1,-1);
        Need(!g.ToolReady && (g.PowerMask&bit)!=0,"power "+g.Gear);
    }
    static void Migration(){
        var profile=new HeistProfile{Season=6,Medals=17,Credits=91,Unlocked=50,LastPaid=122};
        profile.Stars[49]=3;profile.Best[15]=2111;profile.Times[15]=67000;profile.Runs[0]=2111;
        profile.Routes[0]=6;profile.Millis[0]=67000;
        profile.NewSeason();profile.NewSeason();
        Need(profile.Valid && profile.HasArchive && profile.PriorRuns[0]==2111 && profile.PriorBest[15]==2111 &&
            profile.Best[15]==0 && profile.PriorTimes[15]==67000 && profile.Credits==91 &&
            profile.Stars[49]==3 && profile.Medals==17 && profile.LastPaid==122,"score isolation");
        var opts=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        string data=JsonSerializer.Serialize(profile,opts);
        Need(data.Length<18000 && JsonSerializer.Deserialize<HeistProfile>(data,opts).Valid,"cloud profile");
        var slots=Enumerable.Range(0,118).SelectMany(n=>Enumerable.Range(0,3).Select(m=>HeistProfile.Slot(m,n)));
        Need(profile.ExtendStorage(118) && profile.Unlocked==51 && slots.Distinct().Count()==354 &&
            slots.Max()==353 && profile.Stars[49]==3 && profile.Stars[117]==0 && !profile.Valid,"future save protection");
        profile.RememberIntro(105);Need(profile.SawIntro(105) && !profile.SawIntro(41),"mask wrapped");
        var all=new HeistProfile{Caches=HeistProfile.Full,Contracts=HeistProfile.Full,Medals=31<<24};
        Array.Fill(all.Stars,3);
        for(int i=0;i<5;i++)Need(all.Trophy(i) && all.Mastered(i) && all.Wear(7+i) && all.Valid,"costume "+i);
    }
    public static void Verify(string[] tapes){
        Migration();
        var old=File.ReadAllLines("tests/Runner.Tests/archive12/HeistRoutes.txt");
        var scores=JsonSerializer.Deserialize<int[]>(File.ReadAllText("tests/Runner.Tests/archive12/district-scores.json"));
        var gifts=new HashSet<Gift>();var actions=new HashSet<ActionKey>();
        var input=new int[HeistRules.TapeLimit];var keys=new HashSet<string>();
        int restores=0,galleries=0,seals=0,arts=0;
        for(int n=1;n<=tapes.Length;n++){
            var v12=new RunnerGame(n){RuleSet=12};
            int count=HeistRules.Decode(old[n-1],input);
            for(int j=0;j<count;j++)HeistRules.Apply(v12,input[j]);
            Need(v12.Won && !v12.Inside && v12.Score==v12.ReceiptTotal && (n<=10 || scores[n-11]==v12.Score),"legacy "+n);
            var run=new RunnerGame(n);
            Need(run.Evolved && (!run.District || run.Map.Rooms.Length==run.Chapter.Rooms.Length),"room count "+n);
            count=HeistRules.Decode(tapes[n-1],input);
            RunnerGame restored=null;
            for(int j=0;j<count;j++){
                HeistRules.Apply(run,input[j]);
                if(restored!=null){
                    HeistRules.Apply(restored,input[j]);
                    Need(restored.X==run.X && restored.Y==run.Y && restored.Score==run.Score &&
                        restored.Won==run.Won && restored.TrialOpen==run.TrialOpen,"resume mismatch "+n+" tick "+j);
                }
                if(!run.Inside)continue;
                if(run.PassageTick==0){
                    Need(keys.Add(run.Beat.Name),"duplicate passage "+run.Beat.Name);
                    if(run.Seal>0){seals++;Need(run.Armour==4-run.Seal,"boss armour "+n);}
                    if(run.HasLoft){Gallery(DistrictTests.Reload(run));galleries++;}
                    actions.Add(run.TaskKey);
                }
                if(run.PassageTick==25 && gifts.Add(run.Gear))Power(DistrictTests.Reload(run));
                if(run.PassageTick==79){restored=DistrictTests.Reload(run);restores++;}
                if(run.TrialOpen && run.PhaseAge==3){
                    if(run.Seal>0)SealTiming(DistrictTests.Reload(run));
                    Safety(DistrictTests.Reload(run));
                }
            }
            arts|=run.CounterMask;
            Need(run.Won && run.RoomsSolved==run.Chapter.Rooms.Length && (!run.Finale || run.Armour==0),"exit "+n);
        }
        Need(arts==127 && actions.Count==Enum.GetValues<ActionKey>().Length && gifts.Count==9 &&
            galleries==50 && seals==15 && restores==keys.Count,"coverage "+arts+"/"+galleries+"/"+seals);
        Console.WriteLine($"PASS {restores} passage restores, {galleries} secret round trips, {seals} boss seals, {actions.Count} verbs, nine gifts, seven Echo interactions, 50 rules-12 replays and 118-level slot expansion");
    }
}
