using System;
using System.Linq;
using EchoHeist;

static class FlowTests
{
    static void Check(bool ok,string message){
        if(!ok)throw new Exception(message);
    }
    public static void Run(string[] guides){
        Check(RunnerGame.Contact(-121,-96,121,96,66,89),"Diagonal pickup missed");
        Check(RunnerGame.Contact(-100,89,66,89,66,89),"Tangent pickup missed");
        Check(!RunnerGame.Contact(-100,90,100,90,66,89),"Pickup through floor");
        Check(!RunnerGame.Contact(68,-100,68,100,66,89),"Pickup outside suit");
        Check(!RunnerGame.Contact(0,-195,140,0,66,89),"False corner pickup");
        // Probe the original missed edge while jumping and a non-contact directly overhead.
        var edge=new RunnerGame(1){Ground=-1,Invincible=2};
        edge.X=edge.Gems[0].X+61;edge.Y=edge.GemY(0)-16;
        edge.Tick(-1,0,false,false,false);
        Check(edge.Count==1 && edge.Gems[0].Taken,"Touch at the outside of the suit");
        edge.Tick(-1,0,false,false,false);
        Check(edge.Count==1,"Duplicate award");
        var high=new RunnerGame(1){Ground=-1,Invincible=2};
        high.X=high.Gems[0].X;high.Y=high.GemY(0)-55;
        high.Tick(-1,0,false,false,false);
        Check(high.Count==0,"Collected from overhead");

        // A moving player can press Echo a fraction early at a lock. Only one pulse should fire.
        var buffer=new HeistRules.ActionQueue();
        int pulses=0;
        for(int t=0;t<24;t++){
            int actions=buffer.Consume(t==0?4:0,0,Math.Max(0,.26f-t*RunnerGame.Step),true);
            if(actions==4){Check(t>=15,"Echo fired during cooldown");pulses++;}
        }
        Check(pulses==1,"Lost or repeated buffered Echo");

        var tape=new int[HeistRules.TapeLimit];
        int total=0,locks=0,vines=0,slides=0;
        var garden=System.IO.File.ReadAllLines("tests/Runner.Tests/gardens-v11.txt");
        var before=System.IO.File.ReadAllLines("tests/Runner.Tests/ember-v9.txt");
        int[] legacy={4524,4351,5750,5147,5521,5841,7055,6477,7133,8205,
            4743,4844,5336,5170,5933,5961,6863,6568,7346,8288,4888,4888,5584,5452,6379,6012,6489,6198,7054,7278,
            4880,4880,5560,5563,6387,6248,7016,6942,7909,9031,4876,4876,5567,5557,6242,6233,6932,6923,7603,8288};
        for(int n=1;n<=50;n++){
            int length=HeistRules.Decode(guides[n-1],tape);
            var g=new RunnerGame(n,1);
            var old=new RunnerGame(n,1){RuleSet=8};
            int hits=0;
            g.Emit=(fx,x,y)=>{if(fx==RunnerGame.Effect.Pickup)hits++;};
            foreach(var l in g.Ladders)
                Check(g.Deck[l.Bottom].Covers(l.X) && g.Deck[l.Top].Covers(l.X),"Ladder "+n+" x="+l.X);
            foreach(var gem in g.Gems)
                Check(g.Deck[gem.Floor].Covers(gem.X),"Crystal "+n+" x="+gem.X);
            foreach(var trap in g.Map.Traps)Check(g.Deck[trap.Deck].Covers(trap.X),"Trap "+n);
            foreach(var plate in g.Map.Plates)
                Check(g.Deck[plate.Floor].Covers(plate.X),"Switch "+n);
            foreach(var patrol in g.Bots)
                Check(g.Deck[patrol.Deck].Covers(patrol.X),"Patrol "+n);
            if(g.Map.LinkDeck>=0)
                Check(g.Deck[g.Map.LinkDeck].Covers(g.Map.LinkA) && g.Deck[g.Map.LinkDeck].Covers(g.Map.LinkB),"Linked pads "+n);
            for(int i=0;i<length;i++){
                HeistRules.Apply(g,tape[i]);
                Check(g.Count==hits,"Duplicate/missed pickup "+n);
            }
            Check(g.Won && g.All && g.Gems.All(p=>p.Taken),"Incomplete path "+n);
            length=HeistRules.Decode(n>=21 && n<=30?before[n-21]:n>=31 && n<=40?garden[n-31]:System.IO.File.ReadAllLines("tests/Runner.Tests/archive12/HeistRoutes.txt")[n-1],tape);
            for(int i=0;i<length;i++)HeistRules.Apply(old,tape[i]);
            Check(old.Won && old.Score==legacy[n-1],"Legacy score "+n+" = "+old.Score);
            total+=hits;
            Console.WriteLine($"AUDIT {n} | {Vault.Names[n-1]} | {hits} | {g.Ladders.Length} | {g.Map.Rooms?.Length??0} | {g.Score} | {g.Clock:F2}");
            if(!g.District){
                g=new RunnerGame(n,1){Ascending=true};
                if(g.HasCable){
                    g.X=g.Exit;g.Ground=g.Map.Entry;g.Y=g.Deck[g.Ground].Y;
                    for(int i=0;i<12;i++)g.Tick(0,-1,false,i==0,false);
                    Check(g.ZipTicks>0 && g.Hang>0,"Ride "+n);
                    g.Tick(1,0,true,false,false);
                    Check(g.ZipTicks==0 && g.Hang==0 && g.Ground<0 && g.Vy<0,"Dismount "+n);
                }
                for(int i=0;i<g.Deck.Length;i++)if(g.Deck[i].Surface==Surface.Rail){
                    var rail=new RunnerGame(n,1){Ascending=i>=g.Map.Entry,Ground=i,Vx=340,Invincible=1};
                    rail.X=(g.Deck[i].L+g.Deck[i].R)/2;rail.Y=g.Deck[i].Y;
                    rail.Tick(1,0,false,false,false);
                    Check(rail.Slide>0 && rail.Capture().Slide==rail.Slide,"Missing slide "+n);
                    slides++;
                }
                continue;
            }
            foreach(var c in g.Map.Rooms){
                if(c.World==3 && c.Vine){
                    var v=new RunnerGame(n){Section=c.Id,Released=true,Grabbed=true,VineTime=5};
                    Check(v.Recover(true) && !v.Grabbed && !v.Released && v.VineTime==0,"Vine checkpoint "+n);
                    vines++;
                }
                if(c.World!=1)continue;
                for(int k=c.Twin?0:1;k<=1;k++){
                    var b=new RunnerGame(n){Section=c.Id};
                    b.Recover(true);b.Respawn=0;
                    b.RungBells=(1<<k)-1;
                    b.X=c.At(c.Node(k)+153);b.Y=c.Y-c.Depth(k);b.Ground=-1;
                    b.Tick(c.Dir,0,false,false,false,false);
                    Check(b.U==c.Node(k)+153 && b.BellInReach,"Lock outside reach "+n);
                    b.Y+=c.Depth(k)>205?155:-155;
                    Check(b.AtLock && !b.BellInReach,"Wrong depth "+n);
                    b.Y=c.Y-c.Depth(k);
                    b.Tick(c.Dir,0,false,false,true,false);
                    Check((b.RungBells&(1<<k))!=0 && b.Gems[c.Id*3+k].Taken,"Sonar miss "+n);
                    for(int i=0;i<12;i++)b.Tick(c.Dir,0,false,false,true,false);
                    Check(b.U>c.Node(k)+153 && b.Count==1,"Duplicate or blocked "+n);
                    locks++;
                }
            }
        }
        Console.WriteLine($"PASS {total} individual campaign pickups, {locks} sonar walls, {vines} vine resets, {slides} rail decks and all 50 version 8 replays");
    }
}
