using System;
using EchoHeist;
static class SentinelTests {
    static void Require(bool ok,string s){if(!ok)throw new Exception(s);}
    public static void RouteReport(string[] tapes,string folder,string root){
        var variants=new string[3,10];
        foreach(var line in System.IO.File.ReadAllLines(System.IO.Path.Combine(root,"tests/Runner.Tests/difficulty-routes.txt"))){
            var fields=line.Split(' ');
            variants[int.Parse(fields[0]),int.Parse(fields[1])-1]=fields[2];
        }
        var rows=new System.Collections.Generic.List<string>{"Level,District,Vault,Difficulty,Collected,Hits,Echo casts,Warnings,Deflections,Guide frames,Par seconds,Score,Stars,Contract"};
        int[] inputs=new int[HeistRules.TapeLimit];
        int cases=0;
        for(int n=1;n<=50;n++){

            for(int mode=0;mode<3;mode++){
                var path=mode==1?tapes[n-1]:n<=10?variants[mode,n-1]:DistrictGuide.Record(n,mode);
                int len=HeistRules.Decode(path,inputs);
                var g=new RunnerGame(n,mode);
                bool garden=n>=31 && n<=40;
                var legacy=new RunnerGame(n,mode){RuleSet=garden?11:10};
                for(int k=0;k<len;k++){
                    bool original=!g.Inside;
                    HeistRules.Apply(g,inputs[k]);
                    if(!garden && original)HeistRules.Apply(legacy,inputs[k]);
                }
                // Play archived inputs for redesigned crossings, independent of the new pilot.
                if(garden){
                    int prior=HeistRules.Decode(DistrictGuide.Record(n,mode,null,11),inputs);
                    for(int k=0;k<prior;k++)HeistRules.Apply(legacy,inputs[k]);
                    Require(legacy.Won && legacy.Stars==3,"Old garden guide failed "+n);
                }
                Require(!legacy.Won || g.Won,"Previously viable guide failed "+n+"/"+mode);
                if(!garden)Require(legacy.LocksSeen==0 && legacy.Deflections==0,"Old replay changed");
                Require(g.Won && g.Stars==3 && g.Hits==0 && g.Count==g.Gems.Length && g.Score==g.ReceiptTotal && legacy.Won && legacy.Score==legacy.ReceiptTotal,"Guide regression "+n);
                if(g.Won)cases++;
                rows.Add(string.Join(",",n,Vault.DistrictNames[g.Zone],Vault.Names[n-1],mode,g.Count,g.Hits,g.Replays,g.LocksSeen,g.Deflections,len,g.Target,g.Score,g.Stars,HeistProfile.Mission(g)));
            }
        }
        if(!string.IsNullOrEmpty(folder))System.IO.File.WriteAllLines(System.IO.Path.Combine(folder,"campaign.csv"),rows);
        Console.WriteLine($"PASS {cases}/150 difficulty-specific routes complete. Legacy routes retained.");
    }
    public static void Verify(){
        var rewards=new HeistProfile();
        for(int level=1;level<=50;level++){
            var g=new RunnerGame(level){Playing=true,Count=1};
            if(g.Lift>=0)g.Ascending=true;
            g.WatchTicks=g.AttackDelay-1;
            g.Tick(0,0,false,false,false);
            Require(g.LockTicks>0,"No warning "+level);
            g.Tick(0,0,false,false,true);
            Require(g.Deflections==1 && g.StoredGuard && !g.Exposed && g.LockTicks==0,"Counter "+level);
            Require(g.Finale==(level%10==0),"Finale "+level);
            g.RuleSet=10;
            if(g.Lift>=0)g.Ascending=true;
            g.WatchTicks=g.AttackDelay-1;
            g.Tick(0,0,false,false,false);
            Require(g.LockTicks==0,"Legacy strike "+level);
            if(level%10!=0)continue;
            g.RuleSet=11;g.Won=true;g.Deflections=2;
            rewards.Record(g);
            int credits=rewards.Credits;
            rewards.Record(g);
            Require(rewards.Credits==credits || rewards.Clean==10 && rewards.Credits==credits+15,"Duplicate badge");
        }
        Require((rewards.Medals>>24)==127,"District medals");
        var run=new RunnerGame(10){Playing=true,Count=2,Invincible=0};
        void Wait(){
            run.LockTicks=1;run.MarkX=run.X;run.MarkY=run.Y;
            run.Tick(0,0,false,false,false);
        }
        Wait();Require(run.Hits==0 && run.Exposed,"First warning");
        Wait();Require(run.Hits==1 && !run.Exposed,"Unanswered attack");
        var old=new HeistProfile{GoalDay=405,GoalBits=1};
        Require(old.GoalAt(405,0)==405*5%8,"Legacy daily rotation");
        Console.WriteLine("PASS 50 counter windows and legacy guards, two-strike damage, 7 permanent awards");
    }
}
