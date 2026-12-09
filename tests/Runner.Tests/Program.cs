using System;
using ShadowRunner;
using static System.Math;

RunnerGame g=null;
void Check(bool ok,string reason)
{
    if(!ok) throw new Exception($"{reason}, level {g.Level}, x {g.X:F1} y {g.Y:F1} deck {g.Ground}, gems {g.Count}, time {g.Clock:F1}");
}
void Step(float dx=0,float dy=0,bool jump=false,bool dash=false,bool echo=false) => g.Tick(dx,dy,jump,dash,echo);
void Walk(int target)
{
    for(int i=0;i<360 && !g.Won;i++)
    {
        float d=target-g.X;
        if(Abs(d)<10 && Abs(g.Vx)<85 && g.Ground>=0) return;
        Step(Clamp((d-g.Vx*.065f)/32,-1,1));
    }
    Check(g.Won,"Could not walk to "+target);
}
void Ladder(int x,int to,int direction)
{
    Walk(x);
    for(int n=0;n<180 && g.Ground!=to;n++) Step(0,direction);
    Check(g.Ground==to,"Could not use ladder at "+x);
}
void Dock()
{
    for(int n=0;n<460 && RunnerGame.LiftHeight(g.Clock+1)<720;n++) Step();
}
void Verify()
{
    foreach(var gem in g.Gems) if(!gem.Taken) Console.WriteLine($"Missed crystal x {gem.X} on deck {gem.Floor}");
    Check(g.All && g.Won && g.Stars>=1 && g.Score>=500,"Did not exit with all gems");
    int score=g.Score;
    for(int i=0;i<12;i++) Step(-1,0,true,true,true);
    Check(g.Score==score,"Repeat reward");
    Console.WriteLine($"PASS level {g.Level}, {g.Count} gems, {g.Score} points, {g.Hits} hits, {g.Clock:F2} s");
}

g=new RunnerGame(1);
for(int i=0;i<240;i++) Step();
Check(!g.Playing && g.Clock==0,"Timer started without input");
Step(1,0,true,true,true);
Check(g.Echo>0 && g.Dash>0,"Input did not activate both abilities");
float cooldown=g.DashCooldown;
Step(1,0,false,true,true);
Check(g.DashCooldown<cooldown && g.EchoCooldown<RunnerGame.EchoWait,"Cooldown bypass");
g=new RunnerGame(1);
Walk(1020);
Check(g.Ground==3 && g.Count>0,"Automatic gap jump");
Walk(1500); Ladder(1538,5,-1); Walk(1560);
Check(!g.Won,"Portal open too early");
g=new RunnerGame(1);
Step(0,0,false,false,true);
Walk(312); Ladder(427,1,1); Ladder(650,0,1);
Walk(390); Walk(1190); Ladder(650,1,-1); Ladder(900,3,-1);
Walk(1490); Ladder(1538,5,-1); Walk(1560);
Verify();

g=new RunnerGame(2);
Walk(560); Dock(); Walk(824);
Check(g.Ground==g.Lift,"Failed to board lift");
for(int i=0;i<400 && g.Y>330;i++) Step();
Check(g.Ground==g.Lift && Math.Abs(g.Y-g.Deck[g.Lift].Y)<1 && g.Y<490,"Moving dock");
Dock(); Walk(1415);
Ladder(1281,3,-1); Walk(1190); Ladder(1539,5,-1); Walk(1270);
Ladder(1539,3,1); Ladder(1281,1,1); Walk(1410); Walk(1060); Dock(); Walk(824); Walk(465);
Ladder(444,2,-1); Walk(526); Ladder(309,4,-1); Walk(186);
Verify();
g=new RunnerGame(2);
Step(0,0,false,false,true);
for(int i=0;i<192;i++) Step();
for(int i=0;i<190 && g.Hits==0;i++) Step(g.X<740?1:0);
Check(g.Hits==1 && g.Ground==0,"Lava should trigger checkpoint recovery");
Console.WriteLine("PASS cooldowns, repeat rewards, gap jump, lift, lava recovery and locked portal.");
