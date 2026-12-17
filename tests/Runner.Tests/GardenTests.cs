using System;
using System.IO;
using static System.Math;
using EchoHeist;

static class GardenTests {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Gardens: "+name);
    }
    static RunnerGame Island(int level,int part=0){
        var g=new RunnerGame(level){Section=part,Playing=true,Invincible=20};
        var c=g.Room;
        g.Ground=c.Floor+1;g.X=c.At(c.Mid);g.Y=g.GardenFloor;
        for(int i=0;i<part*3+2;i++){g.Gems[i].Taken=true;g.Count++;}
        return g;
    }
    static void Grip(int level,int part,bool hold=false){
        var g=Island(level,part);
        float x=g.X,y=g.Y;
        g.jumpBuffer=.08f;
        g.Tick(0,0,false,false,true,false);
        Check(g.Grabbed && !g.Released && Abs(g.X-x)<1 && Abs(g.Y-y)<1,"snap or stale jump at "+level);
        for(int i=0;i<30;i++){
            g.Tick(0,0,i==9,false,false,false);
            Check(Abs(g.X-x)<16 && Abs(g.Y-y)<9,"jerk "+level);
            x=g.X;y=g.Y;
        }
        Check(g.Grabbed && g.LeapQueued && g.Hang==1,"lost jump "+level);
        var copy=DistrictTests.Reload(g);
        for(int i=0;i<240 && g.Grabbed;i++){
            int aim=g.NeedHigh?-1:g.NeedLow?1:0;
            var input=HeistRules.Pack(g.Room.Dir,aim,0,false);
            HeistRules.Apply(g,input);HeistRules.Apply(copy,input);
            Check(g.X==copy.X && g.Y==copy.Y && g.Notes==copy.Notes && g.Released==copy.Released,"save during swing");
            Check(Abs(g.X-x)<22 && Abs(g.Y-y)<13,"release jerk "+level);
            x=g.X;y=g.Y;
        }
        Check(g.Released && g.BellDone && !g.Grabbed && g.Jumps==1 && g.Replays==1 && g.Vy<0,"release "+level);
        for(int i=0;i<100 && !g.Won && !g.Inside && g.Transfer==0;i++)g.Tick(g.Room.Dir,0,false,false,false,hold);
        Check(g.Hits==0 && (g.Won || g.Inside || g.Transfer>0),"tap-only landing "+level+" at "+g.U+" / "+g.Y);
    }
    static void InteractionChecks(){
        var g=Island(38);
        g.Tick(0,0,false,false,true,false);
        g.Invincible=0;
        for(int i=0;i<8*60;i++)g.Tick(0,0,false,false,false,false);
        Check(g.Hits==0 && g.Grabbed && g.Ground<0,"grip expired or thorn hit in a protected swing");
        g.Tick(-1,0,true,false,false,false);
        for(int i=0;i<130 && !g.Released;i++)g.Tick(-1,0,false,false,false,false);
        Check(g.Released && !g.Grabbed,"missed jump after waiting");
        var thorn=Island(38);
        thorn.X=thorn.Room.At(thorn.Room.HazardX-33);
        thorn.LocalTime=thorn.PulsePeriod-thorn.Room.Form*.37f;
        thorn.Released=true;thorn.Ground=-1;thorn.Invincible=0;
        thorn.Y=thorn.Room.HazardY;
        var other=DistrictTests.Reload(thorn);
        thorn.Tick(-1,0,false,true,false,false);
        other.Tick(-1,0,false,false,false,false);
        Check(thorn.Seeded && !thorn.Thorns && thorn.Hits==0 && other.Hits==1,"thorn counter");
        var skiff=new RunnerGame(35);
        for(int i=0;i<150 && skiff.Ferry<4;i++)skiff.Tick(1,0,false,false,false,false);
        Check(skiff.Ferry==4,"no boarding");
        for(int i=0;i<50;i++)skiff.Tick(-1,0,i==0,false,false,false);
        Check(skiff.Ferry==0 && skiff.Ground==0 && skiff.Hits==0,"return to dock");
        var air=Island(33);
        air.Tick(0,0,false,false,true,false);
        for(int i=0;i<190 && air.Ground<0;i++)air.Tick(0,0,i==4,false,false,false);
        Check(air.Ground==2 && air.Gems[2].Taken && air.Hits==0,"one thumb landing");
        var normal=Island(33);
        normal.EchoCooldown=.19f;
        var buffer=new HeistRules.ActionQueue();
        for(int i=0;i<20;i++){
            int action=buffer.Consume(i==0?4:0,0,normal.EchoCooldown,normal.BloomReady);
            HeistRules.Apply(normal,HeistRules.Pack(0,0,action,false));
        }
        Check(normal.Grabbed && normal.Replays==1,"near-ready Echo on violet");
    }
    // A continuous directional input should always find the island without
    // the guide's precise braking. Vary the approach strength and jump hold.
    static void Approaches(){
        int count=0;
        foreach(float push in new[]{1f,.82f})
        for(int n=31;n<=40;n++){
            var g=new RunnerGame(n);
            var c=g.Room;
            for(int i=0;i<300 && !g.Gems[1].Taken && g.Hits==0;i++)
                g.Tick(c.Dir*push,g.Stem?-1:0,false,false,false,g.Ground<0);
            Check(g.Hits==0 && g.Gems[1].Taken,"held approach "+n+" "+push+" "+g.U+" "+g.Y);
            count++;
        }
        Console.WriteLine($"PASS {count} full and partial stick approaches");
    }
    public static void Verify(string[] guides){
        Approaches();
        InteractionChecks();
        Grip(33,0);Grip(35,1);Grip(37,0);Grip(39,0);Grip(40,0);Grip(40,6);Grip(40,6,true);Grip(33,0,true);
        var early=Island(33);
        early.Ground=-1;early.Y-=96;early.Vy=124;
        for(int i=0;i<60 && !early.Grabbed;i++)early.Tick(.1f,0,false,false,i==0,false);
        Check(early.Grabbed && early.Replays==1,"early cast lost on landing");
        var air=Island(32);
        air.Ground=-1;air.X=air.Room.At(500);air.Y=air.Room.Y-252;
        for(int i=0;i<360;i++)air.Tick(0,0,false,false,false,true);
        Check(air.Hits==0 && air.Y>air.Room.Y-360 && air.Seeded && air.Ground==1,"thermal drop "+air.Hits+" "+air.U+" "+air.Y);
        var lantern=Island(36);
        for(int i=0;i<11;i++)lantern.Tick(0,1,false,false,false,false);
        Check(!lantern.Seeded && !lantern.Solid(3),"lantern opened too early");
        lantern.Tick(0,1,false,false,false,false);
        Check(lantern.Seeded && lantern.Solid(3) && !lantern.Thorns,"lantern release");
        var lotus=Island(34);
        for(int i=0;i<27;i++)lotus.Tick(-1,0,i==0||i==20||i==25,false,false,true);
        Check(lotus.Jumps==2 && lotus.Vy<0 && !lotus.PetalStep,"one extra jump");
        var climb=new RunnerGame(37);
        for(int i=0;i<90 && !climb.OnRungs;i++)climb.Tick(1,-1,false,false,false,false);
        Check(climb.OnRungs,"stem catch");
        climb.Tick(1,-1,true,false,false,true);
        Check(!climb.OnRungs && climb.Vy<0 && climb.grabLock>0,"jump off");
        var owl=Island(39);
        owl.Tick(0,0,false,false,false,false);
        Check(owl.WingWarning,"owl telegraph");
        float aim=owl.WingU;
        for(int i=0;i<22;i++)owl.Tick(1,0,false,false,false,false);
        Check(owl.WingU==aim && owl.U>aim+50,"owl tracked after lock");
        var input=new int[HeistRules.TapeLimit];
        int[] oldScores={4880,4880,5560,5563,6387,6248,7016,6942,7909,9031};
        var old=File.ReadAllLines("tests/Runner.Tests/gardens-v11.txt");
        var expected=System.Text.Json.JsonSerializer.Deserialize<int[]>(File.ReadAllText("tests/Runner.Tests/district-scores.json"));
        int rooms=0,saves=0,stems=0,rides=0,hangs=0;
        for(int n=31;n<=40;n++){
            var legacy=new RunnerGame(n){RuleSet=11};
            int len=HeistRules.Decode(old[n-31],input);
            for(int i=0;i<len;i++)HeistRules.Apply(legacy,input[i]);
            Check(!legacy.Garden && legacy.Won && legacy.Score==oldScores[n-31],"prior score "+n);
            var g=new RunnerGame(n);
            len=HeistRules.Decode(guides[n-1],input);
            bool riding=false,climbing=false,hanging=false;
            for(int i=0;i<len;i++){
                HeistRules.Apply(g,input[i]);
                if(g.Inside || g.Transfer>0)continue;
                if(g.OnRungs && !climbing){climbing=true;stems++;}
                if(g.Ferry==48 && !riding){riding=true;rides++;}
                if(g.Grabbed && !hanging){hanging=true;hangs++;}
                if(g.Ferry==48 || g.SwingTicks==14 || g.OnRungs && g.LadderBlend>.8f && g.Y>g.Perch+52 && g.Y<g.Perch+57){
                    var resumed=DistrictTests.Reload(g);saves++;
                    for(int j=i+1;j<len;j++)HeistRules.Apply(resumed,input[j]);
                    Check(resumed.Won && resumed.Hits==0 && resumed.Score==expected[n-11],"resume "+n);
                }
                if(g.Won || g.Ground==g.Room.Floor+2)Check(!g.NeedsPetals && (!g.Room.Vine || g.Released && g.BellDone),"skipped objective "+n);
            }
            rooms+=g.Map.Rooms.Length;
        }
        Check(stems>=3 && rides>=3 && hangs==8 && saves>=24,"incomplete mechanic coverage");
        Console.WriteLine($"PASS {rooms} garden crossings, {saves} mid-action restores, buffered jumps, early Bloom, thermals, double leap, bells, dive tell and 10 archived v11 runs");
    }
}
