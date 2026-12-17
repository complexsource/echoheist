using System;
using EchoHeist;
static class SentinelTests {
    static void Require(bool ok,string s){if(!ok)throw new Exception(s);}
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
